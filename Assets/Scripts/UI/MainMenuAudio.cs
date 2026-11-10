using UnityEngine;

public class MainMenuAudio : MonoBehaviour
{
    public AudioClip mainMenuMusic;

    void Start()
    {
        if (AudioManager.instance != null && mainMenuMusic != null && AudioManager.instance.musicSource.clip != mainMenuMusic)
        {
            AudioManager.instance.PlayMusic(mainMenuMusic);
        }
    }
}
