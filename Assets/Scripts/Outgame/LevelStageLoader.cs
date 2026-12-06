using UnityEngine;
using WitchCourier;

public sealed class LevelStageLoader : MonoBehaviour
{
    [Tooltip("Optional level for testing MainGameScene directly without the menu.")]
    [SerializeField] LevelData defaultLevel;
    [SerializeField] Transform stageRoot;

    public LevelData LoadedLevel { get; private set; }
    public GameObject LevelInstance { get; private set; }

    void Awake()
    {
        LevelData level = LevelSelector.SelectedLevel != null
            ? LevelSelector.SelectedLevel : defaultLevel;

        if (level == null)
        {
            Debug.LogWarning("No level selected. Open MenuScene or assign a default level to LevelStageLoader.", this);
            return;
        }

        if (level.LevelPrefab == null)
        {
            Debug.LogError($"Level '{level.name}' has no LevelPrefab assigned.", level);
            return;
        }

        Transform parent = stageRoot != null ? stageRoot : transform;
        LevelInstance = Instantiate(level.LevelPrefab, parent, false);
        LevelInstance.transform.localPosition = Vector3.zero;
        LevelInstance.transform.localRotation = Quaternion.identity;
        LevelInstance.SetActive(true);
        LoadedLevel = level;

        var quest = LevelInstance.GetComponentInChildren<DeliveryQuestManager>();
        if (quest != null)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                var hud = root.GetComponentInChildren<WitchGenshinHUD>();
                if (hud == null || hud.Player == null) continue;

                if (quest.Player == null) quest.Player = hud.Player;
                if (hud.QuestManager == null) hud.QuestManager = quest;
                if (hud.AudioDirector != null && hud.AudioDirector.QuestManager == null)
                    hud.AudioDirector.QuestManager = quest;
                break;
            }
        }

        if (level.levelGroup == 0 && level.levelIndex == 0)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var witch in root.GetComponentsInChildren<WitchCourierController>(true))
                    witch.EquipBroomAtSpawn();
            }
        }
    }
}
