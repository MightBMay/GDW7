using Sirenix.OdinInspector;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ResourceBar : MonoBehaviour {
    [Tooltip("Gradient to assign colours to the healthbar based on the percentage value assigned.")]
    [SerializeField, ShowInInspector] Gradient resourceBarGradient;
    [Tooltip("Duration to lerp the secondary slider that indicates how much of a resource change just occured. ")]
    [SerializeField] float deltaLerpDuration = 0.5f;

    float delayedResourcePercent = -1;
    Coroutine delayedResource_CR = null;


    [Space]
    [ToggleGroup("flashOnResourceDecrease", groupTitle: "Flash On Resource Decrease", CollapseOthersOnExpand = false)]
    [Tooltip("flashes the resource bar a colour when the amount of the resource decreases.")]
    [SerializeField] bool flashOnResourceDecrease = true;
    [ToggleGroup("flashOnResourceDecrease"), SerializeField] Color resourceFlashColour = Color.white;
    [ToggleGroup("flashOnResourceDecrease"), SerializeField] float decreaseResourceFlashDuration = 0.25f;
    Coroutine decreaseResourceFlash_CR = null;

    [Space]

    [ToggleGroup("enableShakeOnResourceDecrease", groupTitle: "Shake On Resource Decrease", CollapseOthersOnExpand = false)]
    [Tooltip("shakes the resource bar when the amount of the resource decreases.")]
    [SerializeField] bool enableShakeOnResourceDecrease = true;




    [Tooltip("maximum amplitude of the shake. it shakes more based on the percentage of the total resource that was lost")]
    [ToggleGroup("enableShakeOnResourceDecrease"), SerializeField] float maxShakeAmplitude = 10f;

    [Tooltip("How long to shake for.")]
    [ToggleGroup("enableShakeOnResourceDecrease"), SerializeField] float shakeDuration = 0.5f;

    [ToggleGroup("enableShakeOnResourceDecrease/varyShakeByResourceDelta", groupTitle: "Vary Shake by Resource Delta", CollapseOthersOnExpand = false)]
    [Tooltip("Varies the shake based off the percentage of lost resource comapred to max resource. Applies to both shake amplitude AND duration.")]
    [SerializeField] bool varyShakeByResourceDelta = true;

    [Tooltip("percentage of the resource that must be lost to reach full shake strength.")]
    [ToggleGroup("enableShakeOnResourceDecrease/varyShakeByResourceDelta"),SerializeField, Range(0f, 1f)]
    float fullShakeAtPercentLost = 0.25f;
    
    [
     Tooltip("minimum percentage of the amplitude to use."),
     ToggleGroup("enableShakeOnResourceDecrease/varyShakeByResourceDelta"), 
     SerializeField, 
     NumericStep(0.01f, minValue:0, maxValue:1)
    ]
    
    float minAmplitudePercent = 0.5f;

   
    Coroutine shake_CR = null;






    [Space]
    [ToggleGroup("useResourceChangeTexts", groupTitle: "Resource Change Text", CollapseOthersOnExpand = false)]
    [Tooltip("Prefab for floating texts that appear upon changes in resource. eg, damage numbers. ")]
    [SerializeField] bool useResourceChangeTexts = true;
    [ToggleGroup("useResourceChangeTexts"), SerializeField] GameObject resourceChangeTextPrefab;
    [ToggleGroup("useResourceChangeTexts"), SerializeField] RectTransform resourceChangeTextParent;
    [ToggleGroup("useResourceChangeTexts"), SerializeField, NumericStep(minValue:0,maxValue:10)]
    int centerBiasSamples = 3; // 1 == no bias, higher == stronger bias with more pull to center.
    IObjectPool<ResourceChangeText> resourceChangeTextPool;






    [Tooltip("Rect for the entire resource bar. Used to get the size.")]
    [FoldoutGroup("References"), SerializeField] RectTransform resourceBarContainerRect;

    [FoldoutGroup("References"), SerializeField] Image resourceBarFillImage;
    [FoldoutGroup("References"), SerializeField] Image resourceDeltaFillImage;
    [FoldoutGroup("References"), SerializeField] RectTransform resourceDeltaRect;
    [FoldoutGroup("References"), SerializeField] TMP_Text resourceText;





    private void Awake() {
        if(useResourceChangeTexts)
            resourceChangeTextPool = new ObjectPool<ResourceChangeText>(
                createFunc: CreateFloatingText,
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => Destroy(t.gameObject),
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 16
                );
    }


    ResourceChangeText CreateFloatingText() {

        if (resourceChangeTextPrefab == null) {
            throw new System.Exception($"ResourceChangeTextPrefab on {gameObject.name} was not assigned.");
        }

        var instance = Instantiate(resourceChangeTextPrefab, resourceChangeTextParent)
            .GetComponent<ResourceChangeText>();
        instance.SetPool(resourceChangeTextPool); // items need reference to the pool to release().
        return instance;
    }

    void SpawnResourceChangeText(int resourceDelta, float maxResource, float currentPercent) {
        if (!useResourceChangeTexts) return;

        if (resourceChangeTextPool == null) {
#if UNITY_EDITOR
            if(UnityEditor.EditorApplication.isPlaying) // pool == null is expected behaviour when NOT in playtest. Log if we ARE in playtest.
                Debug.LogWarning("Attempted to spawn resource change text, but the pool has not been initialized.");

#else
            Debug.LogError("Attempted to spawn resource change text, but the pool has not been initialized.");

#endif
            return;
        }

        Vector3 worldPos = GetRandomPercentWorldPosition(currentPercent);
        string text = (resourceDelta >= 0 ? "+" : "") + Mathf.RoundToInt(resourceDelta);

        // magnitude of this change relative to max resource.
        float deltaPercent = Mathf.Abs(resourceDelta) / maxResource;

        // sample the gradient lighter/darker based on how big the change was, not on the bar's absolute position.
        Color color = resourceDelta >= 0 ?
            resourceBarGradient.Evaluate(Mathf.Clamp01(deltaPercent * 1.25f)) :
            resourceBarGradient.Evaluate( (1-deltaPercent) * 0.25f);

        resourceChangeTextPool.Get().Play(worldPos, text, color);
    }

    // gets a random world position where the X value is between 0  and currentPercent on the resource bar.
    // this is weighted to be closer to the center of 0 and currentPercent.
    Vector3 GetRandomPercentWorldPosition(float percent) {
        RectTransform rt = resourceBarFillImage.rectTransform;
        Rect rect = rt.rect;
        float xMin = rect.xMin;
        float xMax = Mathf.Lerp(xMin, rect.xMax, Mathf.Clamp01(percent));

        float sum = 0f;
        for (int i = 0; i < centerBiasSamples; i++)
            sum += Random.Range(0f, 1f);
        float normalized = sum / centerBiasSamples;

        float weightedX = Mathf.Lerp(xMin, xMax, normalized);
        Vector3 localPoint = new Vector3(weightedX, rect.yMax, 0f);
        return rt.TransformPoint(localPoint);
    }


    public void UpdateValue(int delta, int currentResource, int maxResource) {

        float previousResourceAmount = currentResource - delta;

        // Convert resource values to percentages.
        float currentPercent = Mathf.Clamp01((float)currentResource / maxResource); // current remaining percent of resource
        float previousPercent = Mathf.Clamp01((float)previousResourceAmount / maxResource); // percent of resource we had BEFORE this update
        float deltaPercent = Mathf.Clamp01(
            Mathf.Abs((float)delta) / maxResource); // percent of resource change, compared to max resource.

        // this handles the "sliding" of the resource bar.
        resourceBarFillImage.fillAmount = currentPercent;
        resourceBarFillImage.color = resourceBarGradient.Evaluate(currentPercent);

        resourceText.text = $"{currentResource} / {maxResource}";


        // flash white if we took damage.
        if (delta < 0) {
            if (flashOnResourceDecrease) {
                if (decreaseResourceFlash_CR != null) StopCoroutine(decreaseResourceFlash_CR);
                decreaseResourceFlash_CR = StartCoroutine(DecreaseResourceFlash(currentPercent));
            }
            if (enableShakeOnResourceDecrease) {
                if (shake_CR != null) StopCoroutine(shake_CR);
                shake_CR = StartCoroutine(ShakeResourceBar(deltaPercent));

            }
        }


        if (delta != 0 && useResourceChangeTexts) 
            SpawnResourceChangeText(delta, maxResource, currentPercent);


        // handle lerping the resource delta indicatior.
        if (delayedResource_CR == null && delayedResourcePercent == -1)
            delayedResourcePercent = currentPercent;

        if (delayedResource_CR != null)
            StopCoroutine(delayedResource_CR);

        delayedResource_CR = StartCoroutine( LerpResourceDelta(currentPercent) );


      


    }


    private void SetDelayedResource(float currentPercent, float delayedPercent) {
        float min = Mathf.Min(currentPercent, delayedPercent);
        float max = Mathf.Max(currentPercent, delayedPercent);

        float rectSize = resourceBarContainerRect.rect.width;

        resourceDeltaRect.offsetMin =
            new Vector2(rectSize * min, 0f);

        resourceDeltaRect.offsetMax =
            new Vector2(-rectSize * (1f - max), 0f);
    }

    public static readonly Color greyOutDelta = new(0.85f, 0.85f, 0.85f, 1);
    IEnumerator LerpResourceDelta(float target) {
        float start = delayedResourcePercent;
        float elapsed = 0f;

        while (elapsed < deltaLerpDuration) {
            elapsed += Time.deltaTime;

            float t = elapsed / deltaLerpDuration;

            delayedResourcePercent = Mathf.Lerp(start, target, t);

            SetDelayedResource(target, delayedResourcePercent);
            resourceDeltaFillImage.color = resourceBarGradient.Evaluate(delayedResourcePercent) * greyOutDelta;
            yield return null;
        }

        delayedResourcePercent = target;
        SetDelayedResource(target, target);

        delayedResource_CR = null;
    }

    IEnumerator DecreaseResourceFlash(float currentPercent) {
        Color resourceColour = resourceBarGradient.Evaluate(currentPercent);

        float elapsed = 0f;

        while (elapsed < decreaseResourceFlashDuration) {
            elapsed += Time.deltaTime;

            float t = elapsed / decreaseResourceFlashDuration;

            resourceBarFillImage.color = Color.Lerp(
                resourceFlashColour,
                resourceColour,
                t
            );

            yield return null;
        }

        resourceBarFillImage.color = resourceColour;
        decreaseResourceFlash_CR = null;
    }

    IEnumerator ShakeResourceBar(float resourceDeltaPercent) {
        Vector2 originalPosition = resourceBarContainerRect.anchoredPosition;
        float elapsed = 0f;

        float strength = !varyShakeByResourceDelta ? 1 : // if we aren't varying amplitude, strength is always 1.
                            Mathf.Lerp(minAmplitudePercent, 1,
                                Mathf.InverseLerp(0f, fullShakeAtPercentLost, resourceDeltaPercent)
                            );

        

        float duration = shakeDuration * strength; // scale duration by strength, so small hits shake shorter.
        while (elapsed < duration) {
            elapsed += Time.deltaTime;

            float t = elapsed / duration;



            Vector2 offset = Random.insideUnitCircle * (maxShakeAmplitude * strength);

            offset *= 1f - t;

            resourceBarContainerRect.anchoredPosition = originalPosition + offset;

            yield return null;

        }

        resourceBarContainerRect.anchoredPosition = originalPosition;
        shake_CR = null;
    }


}