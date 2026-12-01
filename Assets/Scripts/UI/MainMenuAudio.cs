using UnityEngine;

public class MainMenuAudio : MonoBehaviour
{
    public AudioClip mainMenuMusic;
    public AudioClip uiButton;

    void Start()
    {
        if (AudioManager.instance != null && mainMenuMusic != null && AudioManager.instance.musicSource.clip != mainMenuMusic)
        {
            AudioManager.instance.PlayMusic(mainMenuMusic);
        }
    }

    public void PlaySFX()
    {
        AudioManager.instance.PlaySFX(uiButton);
    }
}
