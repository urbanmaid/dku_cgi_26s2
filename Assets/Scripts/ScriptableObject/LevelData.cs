using UnityEngine;

[CreateAssetMenu(fileName = "LevelData", menuName = "ScriptableObjects/LevelData")]
public class LevelData : ScriptableObject
{
    public string levelName;
    public int levelGroup;
    public int levelIndex;

    [Header("Loaded in Main Stage")]
    public GameObject LevelPrefab;
}
