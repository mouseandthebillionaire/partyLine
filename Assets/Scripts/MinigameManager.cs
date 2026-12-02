using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class MinigameManager : MonoBehaviour
{
    private GameObject game;

    public GameObject               phoneInput;
    public int[]                    inputKeys = new int[6];
    public int[]                    inputTimes = new int[6];
    public GameObject[]             inputDisplayObjects;
    public TextMeshProUGUI[]        inputDisplayTexts = new TextMeshProUGUI[6];

    public GameObject   gameTitle;

    // Display Objects
    public GameObject   inputDisplay;
    public GameObject   winnerDisplay;

    public GameObject   splat;
    public Sprite[]     splatImages;
    public AudioSource  splatAudio;

    // keyNames index 10 is *
    const int starKey = 10;
    readonly List<GameObject> thrownSplats = new List<GameObject>();

    // Audio
    public AudioSource coin, zilch, announcer, gameMusic, crowdReaction, resultRiff;
    public AudioClip[] gameAnnouncements;
    public AudioClip[] gameTracks;
    public AudioClip[] crowdReactions;
    public AudioClip[] resultRiffs;

    // Timer
    public TextMeshProUGUI timerText;
    public float gameDuration = 10f;

    // Minigames
    public GameObject[] minigames;  
    public string[] minigameNames;
    public int currentMinigame = 0;

    // Phone Characters
    public Sprite[] phoneCharacters;
    public Image    phoneCharacterImage;
    public Text     loginStatusText;

    // For testing
    public bool testMode = false;
    public int testMinigame = 0;

    public static MinigameManager S;

    bool scoresHidden;
    bool timerRunning;
    float timerEnds;
    Action timerEnded;

    void Awake() {
        S = this;
    }

    // Start is called before the first frame update
    void Start(){
		Reset();
        LoadMinigame();
		StartCoroutine(ShowTitle());
    }

    private void LoadMinigame() {

        int index = testMode ? testMinigame : GameManager.S.currentMinigame;
        currentMinigame = index;
        game = minigames != null && (uint)index < (uint)minigames.Length ? minigames[index] : null;

        Color backdrop = GameManager.S != null ? GameManager.S.launchColor : Color.black;
        if (GlobalVariables.S != null && GlobalVariables.S.gameColors != null
            && (uint)index < (uint)GlobalVariables.S.gameColors.Length)
            backdrop = GlobalVariables.S.gameColors[index];
        Camera.main.backgroundColor = backdrop;
        MinigameMenu.ClearLaunchFill();
    }

	private IEnumerator ShowTitle() {
        // Show the title text
        string title = minigameNames != null && (uint)currentMinigame < (uint)minigameNames.Length
            ? minigameNames[currentMinigame] : "";
        gameTitle.GetComponent<TextMeshProUGUI>().text = title;
        // Randomly rotate the title slightly
        gameTitle.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-20f, 20f));
		gameTitle.SetActive(false);
        // Play the title music (eventually)
		yield return new WaitForSeconds(1f);
		gameTitle.SetActive(true);
        // Announce the title (eventually)
        // Get the announcement for the current minigame
        AudioClip announcement = gameAnnouncements != null && (uint)currentMinigame < (uint)gameAnnouncements.Length
            ? gameAnnouncements[currentMinigame] : null;
        if (announcement != null && announcer != null) {
            announcer.clip = announcement;
            announcer.Play();
        }
		yield return new WaitForSeconds(2f);
		gameTitle.SetActive(false);
        // Play an end musical stab (eventually)
        LaunchGame();
	}

    private void LaunchGame() {
        if (game == null) return;
        game.SetActive(true);
        ShowInputDisplay();

        // Play Game's music
        if (gameTracks != null && (uint)currentMinigame < (uint)gameTracks.Length) {
            AudioClip track = gameTracks[currentMinigame];
            if (track != null) {
                gameMusic.clip = track;
                gameMusic.Play();
            }
        }
    }

    public void HideInputDisplay()
    {
        scoresHidden = true;
        if (inputDisplay != null)
            inputDisplay.SetActive(false);
    }

    private void ShowInputDisplay() {
        if (scoresHidden) {
            if (inputDisplay != null)
                inputDisplay.SetActive(false);
            return;
        }
        inputDisplay.SetActive(true);
        if (GlobalVariables.S == null) return;

        for (int i = 0; i < inputDisplayObjects.Length; i++) {
            if (GlobalVariables.S.IsLoggedIn(i)) continue;
            inputDisplayObjects[i].GetComponent<Image>().color = Color.grey;
        }
    }

    public void StartTimer(float seconds, Action onEnded = null)
    {
        if (seconds <= 0f) seconds = 20f;
        timerEnds = Time.time + seconds;
        timerEnded = onEnded;
        timerRunning = true;
        if (timerText == null) return;
        timerText.gameObject.SetActive(true);
        timerText.text = Mathf.CeilToInt(seconds).ToString();
    }

    public void StopTimer()
    {
        timerRunning = false;
        timerEnded = null;
    }

    void Update()
    {
        if (!timerRunning) return;

        float left = timerEnds - Time.time;
        if (timerText != null)
            timerText.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
        if (left > 0f) return;

        timerRunning = false;
        Action done = timerEnded;
        timerEnded = null;
        if (done != null)
            done();
    }


    public void EndGame(int? winner = null) {
        StopTimer();
        if (!winner.HasValue)
            winner = CalculateScore();
		game.SetActive(false);
        timerText.gameObject.SetActive(false);
        StartCoroutine(AnnounceWinner(winner.Value));
	}

    public void AnnounceWinner(string announcement)
    {
        StopTimer();
        game.SetActive(false);
        timerText.gameObject.SetActive(false);
        StartCoroutine(AnnounceWinner(-1, announcement));
    }

    private IEnumerator AnnounceWinner(int _winner, string announcement = null) {
        // Stop the game music
        gameMusic.Stop();

        // Hide the inputDisplay
        inputDisplay.SetActive(false);
        // Show the winnerDisplay
        winnerDisplay.SetActive(true);
        TextMeshProUGUI label = winnerDisplay.GetComponentInChildren<TextMeshProUGUI>(true);
        bool custom = !string.IsNullOrEmpty(announcement);
        bool hasWinner = !custom && _winner != 98 && _winner != 99;
        if (label != null) {
            bool won = true;
            if (custom) {
                label.text = announcement;
                won = announcement == "YOU WIN";
            } else if (_winner == 99){
                label.text = "nobody wins";
                won = false;
            } else if (_winner == 98){
                label.text = "it's a tie";
            } else {
                label.text = GlobalVariables.S.phoneNames[_winner] + " wins!";
            }

            int clip = won ? 1 : 0;
            crowdReaction.clip = crowdReactions[clip];
            resultRiff.clip = resultRiffs[clip];
        }
        ShowWinnerCharacter(hasWinner ? _winner : -1);
        // Randomly rotate the winnerDisplay
        winnerDisplay.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-20f, 20f));

        
        // Play the win sound
        resultRiff.Play();
        // Play the yay sound
        crowdReaction.Play();

        // Losers can throw splats for the whole announcement, including the beat after the text hides.
        float hideAt = Time.time + 2f;
        float leaveAt = hideAt + 1f;
        while (Time.time < leaveAt) {
            if (winnerDisplay.activeSelf && Time.time >= hideAt)
                winnerDisplay.SetActive(false);
            PollSplats(_winner);
            yield return null;
        }

        ClearSplats();
        // Go back to the menu for now (but later maybe there's an version that runs through a few minigames?)
        MinigameMenu.ClearLaunchFill();
        GameManager.S.currentState = GameManager.State.MENU;
        SceneManager.LoadScene("Main");
    }

    void ShowWinnerCharacter(int phone)
    {
        if (phoneCharacterImage == null && winnerDisplay != null)
            phoneCharacterImage = winnerDisplay.GetComponentInChildren<Image>(true);
        if (phoneCharacterImage == null) return;

        bool show = phoneCharacters != null
            && (uint)phone < (uint)phoneCharacters.Length
            && phoneCharacters[phone] != null;
        phoneCharacterImage.enabled = show;
        if (show)
            phoneCharacterImage.sprite = phoneCharacters[phone];
    }

    void PollSplats(int winner)
    {
        if (splat == null || PhoneInputManager.S == null || GlobalVariables.S == null) return;

        int phones = GlobalVariables.S.numPhones;
        for (int i = 0; i < phones; i++) {
            if (i == winner) continue;
            if (PhoneInputManager.S.GetButtonDown(i, starKey))
                ThrowSplat(i);
        }
    }

    void ThrowSplat(int phone)
    {
        Transform parent = winnerDisplay.transform.parent;
        GameObject blob = Instantiate(splat, parent);
        thrownSplats.Add(blob);

        // Audio
        splatAudio.pitch = Random.Range(0.75f, 1.75f);
        splatAudio.Play();

        // Position the splat
        RectTransform text = winnerDisplay.transform as RectTransform;
        RectTransform rect = blob.transform as RectTransform;
        if (text != null && rect != null) {
            Vector2 scatter = text.rect.size * 0.3f;
            Vector2 local = new Vector2(Random.Range(-scatter.x, scatter.x), Random.Range(-scatter.y, scatter.y));
            rect.position = text.TransformPoint(local);
            rect.localRotation = Quaternion.Euler(0, 0, Random.Range(-25f, 25f));
            blob.transform.SetSiblingIndex(winnerDisplay.transform.GetSiblingIndex());
        }

        Image image = blob.GetComponent<Image>();
        if (image == null)
            image = blob.GetComponentInChildren<Image>();
        if (image == null) return;

        if (splatImages != null && splatImages.Length > 0)
            image.sprite = splatImages[Random.Range(0, splatImages.Length)];
        if ((uint)phone < (uint)GlobalVariables.S.phoneColors.Length)
            image.color = GlobalVariables.S.phoneColors[phone];
    }

    void ClearSplats()
    {
        for (int i = 0; i < thrownSplats.Count; i++) {
            if (thrownSplats[i] != null)
                Destroy(thrownSplats[i]);
        }
        thrownSplats.Clear();
    }

    public void UpdatePlayerScore(int _playerNum){
        inputTimes[_playerNum]++;
        inputDisplayTexts[_playerNum].text = inputTimes[_playerNum].ToString();
        coin.Play();

    }

    private int CalculateScore()
    {
        int highest = 0;
        int winner  = 99;
        bool tie    = false;

        for (int i = 0; i < inputTimes.Length; i++) {
            if (inputTimes[i] > highest) {
                highest = inputTimes[i];
                winner = i;
                tie = false;
            }
            else if (inputTimes[i] == highest && highest > 0) {
                tie = true;
            }
        }

        // 98 = tie, 99 = nobody scored
        if (tie) return 98;
        return winner;
    }


    private void Reset() {
        scoresHidden = false;

        // Clear the Keys
        for (int i = 0; i < inputKeys.Length; i++) {
            inputKeys[i] = 99;
            inputTimes[i] = 0;
        }

        // Get the inputDisplayTexts
        for (int i = 0; i < inputDisplayTexts.Length; i++) {
            inputDisplayTexts[i] = inputDisplayObjects[i].GetComponentInChildren<TextMeshProUGUI>();
        }

         // Set the inputDisplay Box colors
        for (int i = 0; i < inputDisplayObjects.Length; i++) {
            inputDisplayObjects[i].GetComponent<Image>().color = GlobalVariables.S.phoneColors[i];
        }

        // Hide the inputDisplay
        inputDisplay.SetActive(false);

        // Hide the winnerDisplay
        winnerDisplay.SetActive(false);
        
    }
}