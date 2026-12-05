using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelSelector : MonoBehaviour
{
    [SerializeField] GameObject levelSelectionButtonUnit;
    [SerializeField] LayoutGroup levelSelectionButtonBasis;
    [SerializeField] List<LevelData> levels = new List<LevelData>();
    [SerializeField] string mainStageSceneName = "MainGameScene";

    public static LevelData SelectedLevel { get; private set; }

    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSelection()
    {
        SelectedLevel = null;
    }

    void Start()
    {
        if (levelSelectionButtonUnit == null || levelSelectionButtonBasis == null)
        {
            Debug.LogError("LevelSelector requires a button prefab and a layout group.", this);
            return;
        }

        if (levelSelectionButtonUnit.GetComponent<Button>() == null)
        {
            Debug.LogError("The level selection prefab requires a Button component.", this);
            return;
        }

        if (levels.Count == 0)
        {
            levels.AddRange(Resources.LoadAll<LevelData>("ScriptableObjects/LevelData"));
            levels.Sort((a, b) =>
            {
                int group = a.levelGroup.CompareTo(b.levelGroup);
                return group != 0 ? group : a.levelIndex.CompareTo(b.levelIndex);
            });
        }

        // This layout is dedicated to stage buttons; replace editor preview entries.
        foreach (Transform child in levelSelectionButtonBasis.transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        foreach (LevelData level in levels)
        {
            if (level == null) continue;

            GameObject unit = Instantiate(levelSelectionButtonUnit, levelSelectionButtonBasis.transform, false);
            unit.name = $"Level_{level.levelGroup}-{level.levelIndex}";
            foreach (TMP_Text label in unit.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name == "LevelTitle") label.text = level.levelName;
                else if (label.name == "LevelIndex") label.text = $"{level.levelGroup}-{level.levelIndex}";
            }

            unit.GetComponent<Button>().onClick.AddListener(() => SelectLevel(level));
            unit.SetActive(true);
        }
    }

    public void SelectLevel(LevelData level)
    {
        if (loading || level == null) return;

        if (string.IsNullOrWhiteSpace(mainStageSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mainStageSceneName))
        {
            Debug.LogError($"Add the main stage scene '{mainStageSceneName}' to the build scene list.", this);
            return;
        }

        LevelData previousSelection = SelectedLevel;
        float previousTimeScale = Time.timeScale;
        loading = true;
        SelectedLevel = level;
        Time.timeScale = 1f;
        try
        {
            if (SceneManager.LoadSceneAsync(mainStageSceneName) == null)
                throw new InvalidOperationException("The main stage scene could not be loaded.");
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
