using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Presents the tutorial slide deck and can launch the interactive tutorial scene.
/// Add it beside a UIDocument containing the expected tutorial controls and assign the slide textures and scene name.
/// </summary>
public class TutorialModalController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("UI Toolkit document containing the slide image, page counter, and navigation controls.")]
    [SerializeField] private UIDocument uiDocument;
    [Tooltip("Scene loaded when the player chooses to play the interactive tutorial.")]
    [SerializeField] private string tutorialSceneName = "Tutorial";

    [Header("Tutorial Slides (PNGs)")]
    [Tooltip("Slide textures shown in list order when the tutorial modal is opened.")]
    [SerializeField] private List<Texture2D> tutorialSlides = new List<Texture2D>();

    private VisualElement _overlay;
    private Image _slideImage;
    private Button _closeXButton;
    private Button _backButton;
    private Button _nextButton;
    private Button _confirmButton;
    private Label _pageCounterLabel;
    private Button _playTutorialButton;

    private int _currentIndex = 0;
    private bool _isOpen;

    private void OnEnable()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        var root = uiDocument.rootVisualElement;

        _overlay = root.Q<VisualElement>("tutorial-overlay");
        _slideImage = root.Q<Image>("tutorial-slide-image");
        _closeXButton = root.Q<Button>("btn-close-x");
        _backButton = root.Q<Button>("btn-back");
        _nextButton = root.Q<Button>("btn-next");
        _confirmButton = root.Q<Button>("btn-confirm");
        _playTutorialButton = root.Q<Button>("btn-play-tutorial");
        _pageCounterLabel = root.Q<Label>("page-counter");

        _closeXButton.clicked += CloseModal;
        _backButton.clicked += OnBackClicked;
        _nextButton.clicked += OnNextClicked;
        _confirmButton.clicked += CloseModal;
        if (_playTutorialButton != null) _playTutorialButton.clicked += OnPlayTutorialClicked;

        root.style.display = DisplayStyle.None; // Hide the overlay initially

    }

    private void OnDisable()
    {
        if (_closeXButton != null) _closeXButton.clicked -= CloseModal;
        if (_backButton != null) _backButton.clicked -= OnBackClicked;
        if (_nextButton != null) _nextButton.clicked -= OnNextClicked;
        if (_confirmButton != null) _confirmButton.clicked -= CloseModal;
        if (_playTutorialButton != null) _playTutorialButton.clicked -= OnPlayTutorialClicked;
    }

    private void OnPlayTutorialClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(tutorialSceneName);
    }

    public void OpenModal()
    {
        if (tutorialSlides == null || tutorialSlides.Count == 0)
        {
            Debug.LogWarning("TutorialModalController: No tutorial slides assigned!");
            CloseModal();
            return;
        }

        if (_isOpen) return;
        _currentIndex = 0;
        _isOpen = true;
        uiDocument.rootVisualElement.style.display = DisplayStyle.Flex;
        SoundManager.Instance?.PlayUIOpen();
        UpdateUI();
    }

    private void OnBackClicked()
    {
        if (_currentIndex > 0)
        {
            _currentIndex--;
            UpdateUI();
        }
    }

    private void OnNextClicked()
    {
        if (_currentIndex < tutorialSlides.Count - 1)
        {
            _currentIndex++;
            UpdateUI();
        }
    }

    private void CloseModal()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _currentIndex = 0;
        uiDocument.rootVisualElement.style.display = DisplayStyle.None;
        SoundManager.Instance?.PlayUIClose();
    }

    private void UpdateUI()
    {
        // Update image
        Texture2D currentSlide = tutorialSlides[_currentIndex];

        // Update counter (e.g., "1 / 4")
        _pageCounterLabel.text = $"{_currentIndex + 1} / {tutorialSlides.Count}";
        _slideImage.image = currentSlide;

        // Update button enabled states
        bool isFirstSlide = _currentIndex == 0;
        bool isLastSlide = _currentIndex == tutorialSlides.Count - 1;

        _backButton.SetEnabled(!isFirstSlide);
        _nextButton.SetEnabled(!isLastSlide);
        _confirmButton.SetEnabled(isLastSlide);
    }
}