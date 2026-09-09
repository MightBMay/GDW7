using Sirenix.OdinInspector;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

public class ResourceChangeText : MonoBehaviour {
    [SerializeField] TMP_Text text;
    [FoldoutGroup("Animation"), SerializeField] float floatDistance = 40f;
    [FoldoutGroup("Animation"), SerializeField] float duration = 1f;
    [FoldoutGroup("Animation"), SerializeField] AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    Coroutine playRoutine;
    IObjectPool<ResourceChangeText> pool;

    public void SetPool(IObjectPool<ResourceChangeText> pool) => this.pool = pool;


    public void Play(Vector3 worldPosition, string newText, Color color) {
        transform.position = worldPosition;
        text.text = newText;
        text.color = color;

        if (playRoutine != null) StopCoroutine(playRoutine);
        playRoutine = StartCoroutine(PlayRoutine());
    }


    IEnumerator PlayRoutine() {
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.up * floatDistance;
        Color basecolor = text.color;

        float elapsed = 0;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float  t = elapsed / duration;
            transform.position = Vector3.Lerp(start, end, t);

            text.color = new(basecolor.r, basecolor.g, basecolor.b, fadeCurve.Evaluate(t));
            yield return null;
        }


        playRoutine = null;
        pool?.Release(this);

    }

}
