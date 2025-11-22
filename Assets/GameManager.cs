using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Level Setup")]
    public List<MainLevel> mainLevels = new List<MainLevel>();
    public Image levelImageDisplay;

    [Header("Slot Setup")]
    public GameObject slotPrefab;
    public Transform spawnParent;

    [Header("Spider System")]
    public Transform spider;
    public Transform trophy;
    public float spiderStep = 5f;
    public float spiderSpeed = 2f;
    public float spiderReturnSpeed = 1f;

    [Header("Web Line Settings")]
    public Transform webLine;
    public float baseWebHeight = 1f;
    public float webStretchMultiplier = 0.1f;

    [Header("Sound FX")]
    public AudioSource audioSource;
    public AudioClip correctSFX;
    public AudioClip wrongSFX;

    [Header("Background Music")]
    public AudioSource musicSource;
    public AudioClip backgroundMusic;
    [Range(0f, 1f)]
    public float musicVolume = 0.5f;
    public bool playMusicOnStart = true;

    [Header("Timer")]
    public float levelTime = 30f;
    public TMP_Text timerText;

    [Header("Zoom On Correct")]
    public Transform zoomTarget;
    public float correctZoomScale = 1.15f;
    public float correctZoomDuration = 0.6f;

    [Header("UI Panels")]
    public GameObject homePanel;
    public GameObject resultPanel;
    public Image resultImage;
    public Sprite winResultSprite;
    public Sprite loseResultSprite;
    public float resultPanelDelay = 1f;

    [Header("Play Button")]
    public Button playButton;

    [Header("Result Buttons")]
    public Button homeResultButton;
    public Button replayResultButton;

    [Header("Player Lives")]
    public int maxLives = 3;
    public Image[] lifeIcons;
    public Sprite lifeOnSprite;
    public Sprite lifeOffSprite;

    [Header("Stars UI")]
    public Image[] starIcons = new Image[3];

    [Header("Score UI")]
    public TMP_Text scoreText;

    private Vector3 spiderStartPos;
    private Vector3 trophyStartPos;
    private Transform trophyOriginalParent;
    private bool spiderReturning = false;
    private bool trophyCollected = false;

    private List<LetterSlot> slots = new List<LetterSlot>();
    private int currentLevel = 0;
    private int currentSubLevel = 0;
    private int inputIndex = 0;
    private bool inputEnabled = true;

    private float timeRemaining = 0f;
    private bool gameOver = false;
    private bool gameStarted = false;

    private bool hadWrongAnswerThisSublevel = false;
    private float sublevelStartTime = 0f;

    private int currentLives = 0;

    private int score = 0;

    void Start()
    {
        spiderStartPos = spider.localPosition;

        if (trophy != null)
        {
            trophyStartPos = trophy.localPosition;
            trophyOriginalParent = trophy.parent;
        }

        if (zoomTarget == null)
            zoomTarget = spawnParent != null ? spawnParent : this.transform;

        if (musicSource != null && backgroundMusic != null && playMusicOnStart)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.volume = Mathf.Clamp01(musicVolume);
            musicSource.Play();
        }

        if (playButton != null)
            playButton.onClick.AddListener(StartGame);

        if (homeResultButton != null)
            homeResultButton.onClick.AddListener(OnHomePressed);

        if (replayResultButton != null)
            replayResultButton.onClick.AddListener(OnReplayPressed);

        if (homePanel != null)
        {
            homePanel.SetActive(true);
            inputEnabled = false;
            gameStarted = false;
            if (trophy != null) trophy.gameObject.SetActive(false);
        }

        if (resultPanel != null) resultPanel.SetActive(false);

        ResetStars();

        timeRemaining = 0f;
        UpdateTimerDisplay();

        currentLives = 0;
        UpdateLivesUI();

        Time.timeScale = 1f;

        score = 0;
        UpdateScoreUI();

        LoadCurrentSubLevel();
    }

    void Update()
    {
        HandleKeyboardInput();
        UpdateWebLength();
        UpdateTimer();
    }

    void UpdateWebLength()
    {
        if (webLine == null) return;
        float distance = Mathf.Abs(spider.localPosition.y - spiderStartPos.y);

        webLine.localScale = new Vector3(
            webLine.localScale.x,
            baseWebHeight + (distance * webStretchMultiplier),
            webLine.localScale.z
        );
    }

    public void StartGame()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);

        currentLevel = 0;
        currentSubLevel = 0;

        ClearSlots();
        LoadCurrentSubLevel();

        ResetStars();

        inputEnabled = true;
        gameOver = false;
        gameStarted = true;

        Time.timeScale = 1f;
        timeRemaining = levelTime;

        currentLives = maxLives;
        UpdateLivesUI();
        UpdateTimerDisplay();

        if (spider != null) spider.localPosition = spiderStartPos;
        if (trophy != null)
        {
            trophy.SetParent(trophyOriginalParent);
            trophy.localPosition = trophyStartPos;
            trophy.gameObject.SetActive(true);
            trophyCollected = false;
            spiderReturning = false;
        }

        score = 0;
        UpdateScoreUI();

        PlayMusic();
    }

    void LoadCurrentSubLevel()
    {
        ClearSlots();

        WordLevel wordData = GetCurrentWordLevel();
        if (wordData == null)
        {
            Debug.Log("🔥 GAME COMPLETE!");
            if (resultPanel != null && resultImage != null && winResultSprite != null)
            {
                resultImage.sprite = winResultSprite;
                StartCoroutine(ShowResultAfterDelay(winResultSprite));
            }
            inputEnabled = false;
            gameStarted = false;
            return;
        }

        if (levelImageDisplay != null)
        {
            levelImageDisplay.sprite = wordData.levelImage;
            levelImageDisplay.gameObject.SetActive(wordData.levelImage != null);
        }

        for (int i = 0; i < wordData.fullWord.Length; i++)
        {
            GameObject slotObj = Instantiate(slotPrefab, spawnParent);
            LetterSlot slot = slotObj.GetComponent<LetterSlot>();

            bool locked = wordData.missingPattern[i] != '_';
            char letter = locked ? wordData.missingPattern[i] : ' ';

            slot.SetLetter(letter, locked);
            slots.Add(slot);
        }

        hadWrongAnswerThisSublevel = false;
        sublevelStartTime = Time.time;

        MoveToNextEmpty();
        inputEnabled = true;
    }

    void ResetStars()
    {
        if (starIcons == null) return;
        foreach (var star in starIcons)
            if (star != null)
                star.gameObject.SetActive(false);
    }

    WordLevel GetCurrentWordLevel()
    {
        if (currentLevel >= mainLevels.Count) return null;
        if (currentSubLevel >= mainLevels[currentLevel].subLevels.Count) return null;
        return mainLevels[currentLevel].subLevels[currentSubLevel];
    }

    void HandleKeyboardInput()
    {
        if (!inputEnabled || slots.Count == 0) return;

        if (inputIndex < 0 || inputIndex >= slots.Count) MoveToNextEmpty();

        foreach (char key in Input.inputString)
        {
            if (!char.IsLetter(key)) continue;

            slots[inputIndex].FillLetter(char.ToUpper(key));
            slots[inputIndex].Highlight(false);

            MoveToNextEmpty();
            CheckAnswer();
        }
    }

    void MoveToNextEmpty()
    {
        foreach (var slot in slots) slot.Highlight(false);

        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].IsFilled() && !slots[i].isLocked)
            {
                inputIndex = i;
                slots[inputIndex].Highlight(true);
                return;
            }
        }

        inputIndex = 0;
    }

    void CheckAnswer()
    {
        WordLevel word = GetCurrentWordLevel();
        if (word == null) return;

        string typedWord = "";

        for (int i = 0; i < slots.Count; i++)
        {
            char letter = slots[i].GetLetter();
            if (slots[i].isLocked) letter = word.missingPattern[i];
            typedWord += letter;
        }

        if (typedWord.Trim().ToUpper() == word.fullWord.Trim().ToUpper())
        {
            Debug.Log("🎉 Correct!");

            if (audioSource != null && correctSFX != null)
                audioSource.PlayOneShot(correctSFX);

            bool earnedFast = (Time.time - sublevelStartTime) <= 15f;
            bool earnedFlawless = !hadWrongAnswerThisSublevel;

            int starsEarned = ShowStars(earnedFast, earnedFlawless);

            score += 20;
            score = Mathf.Clamp(score, 0, 100);
            UpdateScoreUI();

            if (zoomTarget != null && correctZoomScale > 0f && correctZoomDuration > 0f)
                StartCoroutine(ZoomInOut());

            inputEnabled = false;
            StartCoroutine(AutoAdvanceToNextSubLevel());
        }
        else if (typedWord.Replace(" ", "").Length == word.fullWord.Length)
        {
            Debug.Log("❌ Wrong Answer!");

            hadWrongAnswerThisSublevel = true;

            currentLives = Mathf.Max(0, currentLives - 1);
            UpdateLivesUI();

            if (audioSource != null && wrongSFX != null)
                audioSource.PlayOneShot(wrongSFX);

            if (currentLives <= 0)
            {
                LoseGame();
                return;
            }

            inputEnabled = false;
            StartCoroutine(WrongAnswerRoutine());
        }
    }

    IEnumerator WrongAnswerRoutine()
    {
        yield return StartCoroutine(ShakeSlots());
        yield return StartCoroutine(MoveSpiderDown());
        ResetUnfilledSlots();

        if (currentLives > 0)
        {
            yield return new WaitForSeconds(0.5f);
            NextSubLevel();
        }
        else
        {
            LoseGame();
        }
    }

    IEnumerator MoveSpiderDown()
    {
        if (spiderReturning) yield break;

        Vector3 start = spider.localPosition;
        Vector3 target = start + new Vector3(0, -spiderStep, 0);

        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * spiderSpeed;
            spider.localPosition = Vector3.Lerp(start, target, t);
            UpdateWebLength();
            yield return null;
        }
    }

    public IEnumerator SpiderGrabTrophy()
    {
        if (trophyCollected || spiderReturning || trophy == null) yield break;

        trophyCollected = true;
        spiderReturning = true;

        trophy.SetParent(spider);

        spider.SetAsLastSibling();

        trophy.localPosition = new Vector3(0f, -0.7f, 0f);

        Vector3 start = spider.localPosition;
        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * spiderReturnSpeed;
            spider.localPosition = Vector3.Lerp(start, spiderStartPos, t);
            UpdateWebLength();
            yield return null;
        }

        trophy.SetParent(trophyOriginalParent);
        trophy.localPosition = trophyStartPos;
        trophy.gameObject.SetActive(false);

        spiderReturning = false;
    }

    IEnumerator ShakeSlots()
    {
        float duration = 0.4f;
        float strength = 10f;

        List<Vector3> originalPositions = new List<Vector3>();
        foreach (var slot in slots) originalPositions.Add(slot.transform.localPosition);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float offset = Mathf.Sin(elapsed * 40f) * strength;

            for (int i = 0; i < slots.Count; i++)
                slots[i].transform.localPosition = originalPositions[i] + new Vector3(offset, 0, 0);

            yield return null;
        }

        for (int i = 0; i < slots.Count; i++)
            slots[i].transform.localPosition = originalPositions[i];
    }

    void ResetUnfilledSlots()
    {
        foreach (var slot in slots)
        {
            if (!slot.isLocked) slot.SetLetter(' ', false);
        }

        MoveToNextEmpty();
    }

    IEnumerator AutoAdvanceToNextSubLevel()
    {
        yield return new WaitForSeconds(0.7f);
        NextSubLevel();
    }

    void NextSubLevel()
    {
        currentSubLevel++;

        if (currentSubLevel >= mainLevels[currentLevel].subLevels.Count)
        {
            ResetStars();

            currentSubLevel = 0;
            currentLevel++;

            if (currentLevel >= mainLevels.Count)
            {
                Debug.Log("🏁 GAME FINISHED!");
                if (resultPanel != null && resultImage != null && winResultSprite != null)
                {
                    resultImage.sprite = winResultSprite;
                    StartCoroutine(ShowResultAfterDelay(winResultSprite));
                }
                inputEnabled = false;
                gameStarted = false;
                return;
            }
        }

        LoadCurrentSubLevel();
    }

    void ClearSlots()
    {
        foreach (Transform child in spawnParent) Destroy(child.gameObject);
        slots.Clear();
    }

    public void PlayMusic()
    {
        if (musicSource == null || backgroundMusic == null) return;
        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.volume = Mathf.Clamp01(musicVolume);
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null) return;
        musicSource.Stop();
    }

    public void SetMusicVolume(float volume)
    {
        if (musicSource == null) return;
        musicSource.volume = Mathf.Clamp01(volume);
    }

    void UpdateTimer()
    {
        if (!gameStarted) return;
        if (gameOver) return;

        if (timeRemaining <= 0f) return;

        if (!inputEnabled) return;

        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            OnTimeOver();
        }

        UpdateTimerDisplay();
    }

    void UpdateTimerDisplay()
    {
        if (timerText == null) return;
        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    int ShowStars(bool fast, bool flawless)
    {
        if (starIcons == null) return 1;

        int stars = 1;

        if (flawless) stars++;
        if (fast) stars++;

        stars = Mathf.Clamp(stars, 1, starIcons.Length);

        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] == null) continue;
            starIcons[i].gameObject.SetActive(i < stars);
        }

        return stars;
    }

    void OnTimeOver()
    {
        gameOver = true;
        inputEnabled = false;
        gameStarted = false;
        Debug.Log("⏰ Time's up! Game Over!");

        Time.timeScale = 1f;

        if (audioSource != null && wrongSFX != null)
            audioSource.PlayOneShot(wrongSFX);

        if (musicSource != null)
            musicSource.Stop();

        if (resultPanel != null && resultImage != null && loseResultSprite != null)
        {
            resultImage.sprite = loseResultSprite;
            StartCoroutine(ShowResultAfterDelay(loseResultSprite));
        }
    }

    [System.Serializable]
    public class WordLevel
    {
        public string fullWord;
        public string missingPattern;
        public Sprite levelImage;
    }

    [System.Serializable]
    public class MainLevel
    {
        public string levelName;
        public List<WordLevel> subLevels = new List<WordLevel>();
    }

    void UpdateLivesUI()
    {
        if (lifeIcons == null || lifeIcons.Length == 0) return;

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null) continue;
            bool on = i < currentLives;
            if (lifeOnSprite != null && lifeOffSprite != null)
            {
                lifeIcons[i].sprite = on ? lifeOnSprite : lifeOffSprite;
                lifeIcons[i].gameObject.SetActive(true);
            }
            else
            {
                lifeIcons[i].gameObject.SetActive(on);
            }
        }
    }

    void LoseGame()
    {
        gameOver = true;
        inputEnabled = false;
        gameStarted = false;

        Time.timeScale = 1f;

        Debug.Log("💀 Player has no lives left. Game Over.");

        if (audioSource != null && wrongSFX != null)
            audioSource.PlayOneShot(wrongSFX);

        if (musicSource != null)
            musicSource.Stop();

        if (resultPanel != null && resultImage != null && loseResultSprite != null)
        {
            resultImage.sprite = loseResultSprite;
            StartCoroutine(ShowResultAfterDelay(loseResultSprite));
        }
    }

    private IEnumerator ShowResultAfterDelay(Sprite sprite)
    {
        if (resultPanel == null || resultImage == null) yield break;

        resultPanel.SetActive(false);
        resultImage.sprite = sprite;

        yield return new WaitForSecondsRealtime(resultPanelDelay);

        if (homePanel != null && homePanel.activeSelf)
            yield break;

        resultPanel.SetActive(true);
    }

    public void OnHomePressed()
    {
        if (resultPanel != null) resultPanel.SetActive(false);
        if (homePanel != null) homePanel.SetActive(true);

        inputEnabled = false;
        gameStarted = false;
        gameOver = false;

        currentLevel = 0;
        currentSubLevel = 0;
        timeRemaining = levelTime;
        currentLives = 0;

        score = 0;
        UpdateScoreUI();

        ResetStars();

        UpdateTimerDisplay();
        UpdateLivesUI();

        ClearSlots();

        if (spider != null) spider.localPosition = spiderStartPos;
        if (trophy != null)
        {
            trophy.SetParent(trophyOriginalParent);
            trophy.localPosition = trophyStartPos;
            trophy.gameObject.SetActive(false);
            trophyCollected = false;
            spiderReturning = false;
        }

        if (musicSource != null) musicSource.Stop();
    }

    public void OnReplayPressed()
    {
        if (resultPanel != null) resultPanel.SetActive(false);
        StartGame();
    }

    IEnumerator ZoomInOut()
    {
        if (zoomTarget == null) yield break;

        Vector3 originalScale = zoomTarget.localScale;
        Vector3 targetScale = originalScale * correctZoomScale;

        float half = correctZoomDuration * 0.5f;
        float t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float lerp = Mathf.SmoothStep(0f, 1f, t / half);
            zoomTarget.localScale = Vector3.Lerp(originalScale, targetScale, lerp);
            yield return null;
        }

        zoomTarget.localScale = targetScale;

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float lerp = Mathf.SmoothStep(0f, 1f, t / half);
            zoomTarget.localScale = Vector3.Lerp(targetScale, originalScale, lerp);
            yield return null;
        }

        zoomTarget.localScale = originalScale;
    }

    void UpdateScoreUI()
    {
        if (scoreText == null) return;
        scoreText.text = string.Format("{0}", Mathf.Clamp(score, 0, 100));
    }
}
