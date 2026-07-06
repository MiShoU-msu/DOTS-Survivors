using System.Collections;
using System.Threading.Tasks;
using TMPro;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUIController : UIPanel
{
    protected override string PresenterPath => "UI.Game.GameUIPresenter";

    [SerializeField] private TextMeshProUGUI _gemsCollectedText;
    [SerializeField] private GameObject _gameOverPanel;
    [SerializeField] private Button _quitButton;
        
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private Button _pauseResumeButton;
    [SerializeField] private Button _pauseQuitButton;
        
    protected override void BindUI()
    {
        _quitButton.onClick.AddListener(() =>
        {
            DispatchUI("QuitClick");
        });
        _pauseResumeButton.onClick.AddListener(() =>
        {
            DispatchUI("PauseClick");
        });
        _pauseQuitButton.onClick.AddListener(() =>
        {
            DispatchUI("QuitClick");
        });
    }
    protected override void UnbindUI()
    {
        _quitButton.onClick.RemoveAllListeners();
        _pauseResumeButton.onClick.RemoveAllListeners();
        _pauseQuitButton.onClick.RemoveAllListeners();
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleGamePause();
        }
        if (Input.GetKeyDown(KeyCode.T))
        {
            DispatchUI("TestClick");
        }
    }

    private void ToggleGamePause()
    {
        DispatchUI("PauseClick");
    }

    public void SetPausePanel(bool value)
    {
        _pausePanel.SetActive(value);
    }

    public void UpdateGemsCollectedText(int gemsCollected)
    {
        _gemsCollectedText.text = $"{gemsCollected}";
    }

    public void ShowGameOverUI()
    {
        StartCoroutine(ShowGameOverUICoroutine());
    }

    private IEnumerator ShowGameOverUICoroutine()
    {
        yield return new WaitForSeconds(1.5f);

        _gameOverPanel.SetActive(true);
    }
}
