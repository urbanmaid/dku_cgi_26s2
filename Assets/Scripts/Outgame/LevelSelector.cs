using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WitchCourier;

public class LevelSelector : WitchCourierMainMenu
{
    [SerializeField] List<LevelData> levels = new List<LevelData>();
    [SerializeField] string mainStageSceneName = "MainGameScene";

    public static LevelData SelectedLevel { get; private set; }

    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSelection()
    {
        SelectedLevel = null;
    }

    protected override IReadOnlyList<(string Caption, Action Start)> GetLevelEntries()
    {
        IReadOnlyList<LevelData> availableLevels = levels;
        if (levels.Count == 0)
        {
            var resourceLevels = Resources.LoadAll<LevelData>("ScriptableObjects/LevelData");
            Array.Sort(resourceLevels, (a, b) =>
            {
                int group = a.levelGroup.CompareTo(b.levelGroup);
                return group != 0 ? group : a.levelIndex.CompareTo(b.levelIndex);
            });
            availableLevels = resourceLevels;
        }

        var entries = new List<(string Caption, Action Start)>(availableLevels.Count);
        foreach (LevelData level in availableLevels)
        {
            if (level == null) continue;

            string number = $"{level.levelGroup}-{level.levelIndex}";
            string caption = string.IsNullOrWhiteSpace(level.levelName) ? number : $"{number}  {level.levelName}";
            if (level.levelGroup == 0 && level.levelIndex == 0)
                caption = level.levelName ?? string.Empty;
            bool playable = level.LevelPrefab != null || !string.IsNullOrWhiteSpace(level.SceneName);
            Action start = playable ? () => SelectLevel(level) : null;
            entries.Add((caption, start));
        }
        return entries;
    }

    public void SelectLevel(LevelData level)
    {
        if (loading || level == null) return;

        string sceneName = string.IsNullOrWhiteSpace(level.SceneName) ? mainStageSceneName : level.SceneName;
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Add the stage scene '{sceneName}' to the build scene list.", this);
            return;
        }

        LevelData previousSelection = SelectedLevel;
        float previousTimeScale = Time.timeScale;
        loading = true;
        SelectedLevel = level;
        Time.timeScale = 1f;
        try
        {
            if (SceneManager.LoadSceneAsync(sceneName) == null)
                throw new InvalidOperationException($"The stage scene '{sceneName}' could not be loaded.");
        }
        catch (Exception exception)
        {
            loading = false;
            SelectedLevel = previousSelection;
            Time.timeScale = previousTimeScale;
            Debug.LogException(exception, this);
        }
    }
}
