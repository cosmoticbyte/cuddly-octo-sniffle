using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SheruBhai.Core
{
    public sealed class SceneManagerController
    {
        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }

        public IEnumerator Load(string sceneName, Action completed = null)
        {
            if (IsLoading) yield break;
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
                throw new ArgumentException("Scene is not enabled in build settings: " + sceneName);
            IsLoading = true;
            Progress = 0f;
            try
            {
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (operation == null) throw new InvalidOperationException("Could not load " + sceneName);
                while (!operation.isDone)
                {
                    Progress = Mathf.Clamp01(operation.progress / 0.9f);
                    yield return null;
                }
                Progress = 1f;
            }
            finally { IsLoading = false; }
            completed?.Invoke();
        }
    }
}
