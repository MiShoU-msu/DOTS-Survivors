using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : UIPanel
{
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _quitButton;

    protected override string PresenterPath => "UI.MainMenu.MainMenuPresenter";

    protected override void BindUI()
    {
        _playButton.onClick.AddListener(() =>
        {
            DispatchUI("StartGameClick");
        });
        _quitButton.onClick.AddListener(() =>
        {
            DispatchUI("QuitGameClick");
        });
    }
    protected override void UnbindUI()
    {
        _playButton.onClick.RemoveAllListeners();
        _quitButton.onClick.RemoveAllListeners();
    }
}