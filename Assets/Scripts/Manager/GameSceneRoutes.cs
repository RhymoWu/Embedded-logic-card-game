using UnityEngine.SceneManagement;

public static class GameSceneRoutes
{
    public const string MainMenuSceneName = "MainMenu";
    public const string BattleSceneName = "CardTestScene";

    public static void LoadMainMenu()
    {
        UnityEngine.Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuSceneName);
    }

    public static void LoadBattleScene()
    {
        UnityEngine.Time.timeScale = 1f;
        SceneManager.LoadScene(BattleSceneName);
    }
}
