
using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;
using VRC.Udon;


namespace Vincil.VUSharp.Audio
{
    public enum AudioPriority
    {
        Low,
        Medium,
        High,
        Max
    }

    public abstract class AudioManager : UdonSharpBehaviour
    {
        public static string GetHierarchyPath()
        {
            return "/AudioManager";
        }
        public static AudioManager Instance()
        {
            AudioManager audioManager = GameObject.Find("/AudioManager").GetComponent<AudioManager>();
            if (audioManager == null)
            {
                Debug.LogError("Failed to find Audio Manager!");
            }
            return audioManager;
        }

        public abstract void _Initialize();

        public abstract int PlayFeedbackAudio(GameObject dataPrefabGameObject, bool isLooping = false);
        public abstract int PlayAudio(GameObject dataPrefabGameObject, Transform transformToConstrainTo, AudioPriority priority, bool isLooping = false);
        public abstract int PlayAudio(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, bool isLooping = false);
        /// <summary>
        /// Plays like PlayAudio, with the data's volume and pitch multiplied by volumeScale and pitchScale.
        /// </summary>
        public abstract int PlayAudioWithVolumeAndPitch(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, float volumeScale, float pitchScale, bool isLooping = false);
        public abstract int PlayAudioWithOverrides(GameObject dataPrefabGameObject, Transform transformToConstrainTo, AudioPriority priority, bool isLooping, bool is3d, float near = 0, float far = 0, float volumetricRadius = 0);
        public abstract int PlayAudioWithOverrides(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, bool isLooping, bool is3d, float near = 0, float far = 0, float volumetricRadius = 0);
        /// <summary>
        /// Muffles every 3D sound this manager plays, both sounds already playing and new ones, until called again with amount 0.
        /// Sounds inside clearArea stay clear, and 2D sounds are never muffled. Local only. Call it repeatedly with a changing amount to fade.
        /// </summary>
        /// <param name="amount">0 = normal, 1 = fully muffled.</param>
        /// <param name="volumeScale">Volume multiplier when fully muffled.</param>
        /// <param name="cutoffFrequency">Low-pass cutoff in Hz when fully muffled. Lower is duller. Needs an AudioLowPassFilter on the audio
        /// player object (the AudioManager prefab has one); without it only the volume changes.</param>
        /// <param name="clearArea">World-space box whose sounds are not muffled. A size of zero muffles everything.</param>
        public abstract void SetMuffle(float amount, float volumeScale, float cutoffFrequency, Bounds clearArea);
        public abstract bool StopAudio(int playId);
        public abstract void StopAllAudio();
    }
}

