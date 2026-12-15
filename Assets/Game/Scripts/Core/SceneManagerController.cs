using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SheruBhai.Core
{
    // Owns scene transitions. When the Loading scene is in build settings every
    // transition is staged through it so loading progress is visible and playable.
    public sealed class SceneManagerController
    {
        private readonly FoundationSettings settings;

        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }
        public string TargetScene { get; private set; }
        public string LoadingSceneName => settings != null && !string.IsNullOrWhiteSpace(settings.loadingScene)
            ? settings.loadingScene
            : "Loading";

        public SceneManagerController(FoundationSettings settings)
        {
            this.settings = settings;
        }

        public IEnumerator Load(string sceneName, Action completed = null)
        {
            if (IsLoading) yield break;
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
                throw new ArgumentException("Scene is not enabled in build settings: " + sceneName);
            IsLoading = true;
            Progress = 0f;
            TargetScene = sceneName;
            try
            {
                string loadingScene = LoadingSceneName;
                bool staged = sceneName != loadingScene && Application.CanStreamedLevelBeLoaded(loadingScene);
                if (staged)
                {
                    var loadingOperation = SceneManager.LoadSceneAsync(loadingScene, LoadSceneMode.Single);
                    if (loadingOperation == null) throw new InvalidOperationException("Could not load " + loadingScene);
                    while (!loadingOperation.isDone)
                    {
                        Progress = 0.15f * Mathf.Clamp01(loadingOperation.progress / 0.9f);
                        yield return null;
                    }
                    Progress = 0.15f;
                }

                float minimumSeconds = staged && settings != null ? Mathf.Max(0f, settings.loadingScreenMinSeconds) : 0f;
                float holdUntil = Time.unscaledTime + minimumSeconds;
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (operation == null) throw new InvalidOperationException("Could not load " + sceneName);
                if (staged)
                {
                    operation.allowSceneActivation = false;
                    float readyDeadline = Time.unscaledTime + 30f;
                    while (operation.progress < 0.9f && Time.unscaledTime < readyDeadline)
                    {
                        Progress = 0.15f + 0.75f * Mathf.Clamp01(operation.progress / 0.9f);
                        yield return null;
                    }
                    Progress = 0.9f;
                    while (Time.unscaledTime < holdUntil) yield return null;
                    Progress = 0.96f;
                    operation.allowSceneActivation = true;
                }
                while (!operation.isDone)
                {
                    if (!staged) Progress = Mathf.Clamp01(operation.progress / 0.9f);
                    yield return null;
                }
                Progress = 1f;
            }
            finally
            {
                IsLoading = false;
                TargetScene = null;
            }
            completed?.Invoke();
        }
    }
}
