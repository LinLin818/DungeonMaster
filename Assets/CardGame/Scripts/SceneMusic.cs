using UnityEngine;

// Put one of these in each scene and drag in the track that scene should play.
// Scenes with the same track (like all the town scenes) keep the music going
// without restarting it.
public sealed class SceneMusic : MonoBehaviour
{
    [SerializeField] AudioClip music;
    [SerializeField, Min(0f)] float fadeSeconds = 1f;

    void Start() => MusicPlayer.Play(music, fadeSeconds);
}