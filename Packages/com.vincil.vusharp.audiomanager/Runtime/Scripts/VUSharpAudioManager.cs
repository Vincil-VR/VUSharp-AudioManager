
using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;

namespace Vincil.VUSharp.Audio
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class VUSharpAudioManager : AudioManager
    {
        [SerializeField] private int maxAudioSources = 24; // Total number of audio sources to use
        [SerializeField] GameObject audioPlayerObjectToUse;

        private AudioPlayer[] audioPlayers;
        private int[] audioPlayersUsagePriority;
        private int[] audioPlayersStopId;

        private int afterLastUsedAudioIndex;

        DataDictionary cachedAudioData = new DataDictionary();

        

        private int stoppableUIDCounter = 0;

        private bool isInitialized = false;
        private void Start()
        {
            _Initialize();
        }
        public  override void _Initialize()
        {
            if (isInitialized) return;
            isInitialized = true;

            Init();
        }
        private void Init()
        {
            if (audioPlayerObjectToUse == null)
            {
                Debug.LogError($"{nameof(audioPlayerObjectToUse)} not set", this);
                return;
            }
            audioPlayerObjectToUse.transform.parent = null;

            audioPlayers = new AudioPlayer[maxAudioSources];

            for (int i = 0; i < audioPlayers.Length; i++)
            {
                GameObject go = i == 0 ? audioPlayerObjectToUse : Instantiate(audioPlayerObjectToUse);
                AudioPlayer player = go.GetComponent<AudioPlayer>();
                if (player != null)
                {
                    player.Setup(this, i);
                    audioPlayers[i] = player;
                }
                else
                {
                    Debug.LogError($"AudioPlayer missing from {go.name}", this);
                }
            }

            audioPlayersUsagePriority = new int[maxAudioSources];
            audioPlayersStopId = new int[maxAudioSources];
            for (int i = 0; i < maxAudioSources; i++)
            {
                audioPlayersUsagePriority[i] = -1;
            }
            for (int i = 0; i < maxAudioSources; i++)
            {
                audioPlayersStopId[i] = -1;
            }
        }

        public override int PlayFeedbackAudio(GameObject dataPrefabGameObject, bool isLooping = false)
        {
            return PlayAudio(dataPrefabGameObject, Vector3.zero, AudioPriority.Max, isLooping);
        }

        public override int PlayAudio(GameObject dataPrefabGameObject, Transform transformToConstrainTo, AudioPriority priority, bool isLooping = false)
        {
            AudioData data = GetOrCreateAudioDataInstance(dataPrefabGameObject);
            if (data == null) return -1;
            int stopId;
            AudioPlayer audioPlayer = GetNextFreeAudioPlayer(priority, out stopId);
            audioPlayer.Play(data, transformToConstrainTo, isLooping);
            return stopId;
        }

        public override int PlayAudio(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, bool isLooping = false)
        {
            AudioData data = GetOrCreateAudioDataInstance(dataPrefabGameObject);
            if (data == null) return -1;
            int stopId;
            AudioPlayer audioPlayer = GetNextFreeAudioPlayer(priority, out stopId);
            audioPlayer.Play(data, position, isLooping);
            return stopId;
        }

        public override int PlayAudioWithVolumeAndPitch(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, float volumeScale, float pitchScale, bool isLooping = false)
        {
            AudioData data = GetOrCreateAudioDataInstance(dataPrefabGameObject);
            if (data == null) return -1;
            int stopId;
            AudioPlayer audioPlayer = GetNextFreeAudioPlayer(priority, out stopId);
            audioPlayer.PlayWithVolumeAndPitch(data, position, isLooping, volumeScale, pitchScale);
            return stopId;
        }

        public override int PlayAudioWithOverrides(GameObject dataPrefabGameObject, Transform transformToConstrainTo, AudioPriority priority, bool isLooping, bool is3d, float near = 0, float far = 0, float volumetricRadius = 0)
        {
            AudioData data = GetOrCreateAudioDataInstance(dataPrefabGameObject);
            if (data == null) return -1;
            int stopId;
            AudioPlayer audioPlayer = GetNextFreeAudioPlayer(priority, out stopId);
            audioPlayer.PlayWithOverrides(data, transformToConstrainTo, isLooping, is3d, near, far, volumetricRadius);
            return stopId;
        }

        public override int PlayAudioWithOverrides(GameObject dataPrefabGameObject, Vector3 position, AudioPriority priority, bool isLooping, bool is3d, float near = 0, float far = 0, float volumetricRadius = 0)
        {
            AudioData data = GetOrCreateAudioDataInstance(dataPrefabGameObject);
            if (data == null) return -1;
            int stopId;
            AudioPlayer audioPlayer = GetNextFreeAudioPlayer(priority, out stopId);
            audioPlayer.PlayWithOverrides(data, position, isLooping, is3d, near, far, volumetricRadius);
            return stopId;
        }

        public override void SetMuffle(float amount, float volumeScale, float cutoffFrequency, Bounds clearArea)
        {
            _Initialize();
            if (audioPlayers == null) return;
            for (int i = 0; i < audioPlayers.Length; i++)
            {
                if (audioPlayers[i] != null) audioPlayers[i].SetMuffle(amount, volumeScale, cutoffFrequency, clearArea);
            }
        }

        public override bool StopAudio(int stopId)
        {
            int index = Array.IndexOf(audioPlayersStopId, stopId);
            if (stopId >= 0 && index != -1) // idle players have stop id -1
            {
                audioPlayers[index].ForceStop();
                return true;
            }
            return false;
        }

        public override void StopAllAudio()
        {
            for (int i = 0; i < audioPlayers.Length; i++)
            {
                if (audioPlayersUsagePriority[i] != -1)
                {
                    audioPlayers[i].ForceStop();
                }
            }
        }

        internal void ReportAudioPlayerStoppedPlaying(int audioPlayerId)
        {
            audioPlayersStopId[audioPlayerId] = -1;
            audioPlayersUsagePriority[audioPlayerId] = -1;
        }

        private AudioPlayer GetNextFreeAudioPlayer(AudioPriority priority, out int stopId)
        {
            int index = -1;
            int priorityToOverride = -2;
            while (index == -1 && priorityToOverride <= (int)priority)
            {
                priorityToOverride++;
                index = Array.IndexOf(audioPlayersUsagePriority, priorityToOverride, afterLastUsedAudioIndex);
                if (index == -1) index = Array.IndexOf(audioPlayersUsagePriority, priorityToOverride); // wrap around to the start
            }

            if(index == -1)
            {
                Debug.LogError("Couldn't find any valid audio players to use!  Using fallback!", this);
                index = (afterLastUsedAudioIndex + 1) % audioPlayers.Length; 
            }

            if (priorityToOverride > -1)
            {
                Debug.Log("All audio players in use.  Overwriting playing audio", this);
                audioPlayers[index].ForceStop();
            }
            
            if (priorityToOverride == (int)AudioPriority.Max) Debug.LogWarning("Overwriting max priority audio source!", this);

            afterLastUsedAudioIndex = (index + 1) % audioPlayers.Length;

            stopId = stoppableUIDCounter++;
            audioPlayersStopId[index] = stopId;
            audioPlayersUsagePriority[index] =  (int)priority;

            return audioPlayers[index];
        }

        /// <summary>
        /// Returns null if the object isn't an AudioData prefab. That can happen in uploaded worlds only: a prefab's reference to another prefab
        /// can resolve to the wrong object there.
        /// </summary>
        private AudioData GetOrCreateAudioDataInstance(GameObject audioDataPrefab)
        {
            if (audioDataPrefab == null)
            {
                Debug.LogError("Tried to play a sound without an AudioData prefab!", this);
                return null;
            }
            if (cachedAudioData.TryGetValue(audioDataPrefab.name, TokenType.Reference, out DataToken token))
            {
                return (AudioData)token.Reference;
            }
            else
            {
                GameObject audioDataGO = Instantiate(audioDataPrefab, transform);
                AudioData audioData = audioDataGO.GetComponent<AudioData>();
                if (audioData == null)
                {
                    Debug.LogError($"Can't play {audioDataPrefab.name} as a sound: it has no AudioData. Check the reference of whatever plays it.", this);
                    Destroy(audioDataGO);
                    return null;
                }
                cachedAudioData.SetValue(audioDataPrefab.name, new DataToken(audioData));
                return audioData;
            }
        }
    }
}
