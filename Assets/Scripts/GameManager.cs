using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{    
    public int currentMinigame;

    // Backdrop used when a dialed game has no entry in gameColors.
    public Color launchColor = Color.black;

    // Signs every phone in on the menu, then plays the minigame for phones with no handset.
    public bool documenting;

    // On the menu, type a minigame number and press return to launch it.
    public bool testing;
    
    public static GameManager S;
    
    public enum State
    {
        MENU,
        MINIGAME
    }

    public State currentState;

    static Coroutine loginRoutine;
    static GameManager loginRunner;

    void Awake()
    {
        S = this;
        DontDestroyOnLoad(this.gameObject);
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentState = State.MENU;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // Menu setup clears logins first, then calls this.
    public void LogInAllPhones()
    {
        if (!documenting || MinigameMenu.S == null || MinigameMenu.S.phones == null) return;
        if (loginRoutine != null && loginRunner != null)
            loginRunner.StopCoroutine(loginRoutine);
        loginRunner = this;
        loginRoutine = StartCoroutine(LogInOverTime());
    }

    // Each phone joins at its own moment during the first two seconds.
    IEnumerator LogInOverTime()
    {
        int count = MinigameMenu.S.phones.Length;
        var order = new int[count];
        var at = new float[count];
        for (int i = 0; i < count; i++)
        {
            order[i] = i;
            at[i] = Random.Range(0f, 2f);
        }

        for (int i = 0; i < count; i++)
        {
            for (int j = i + 1; j < count; j++)
            {
                if (at[j] >= at[i]) continue;
                float swapAt = at[i];
                at[i] = at[j];
                at[j] = swapAt;
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }
        }

        float elapsed = 0f;
        for (int i = 0; i < count; i++)
        {
            float wait = at[i] - elapsed;
            if (wait > 0f)
                yield return new WaitForSeconds(wait);
            elapsed = at[i];
            if (MinigameMenu.S == null) yield break;
            MinigameMenu.S.LogIn(order[i]);
        }

        loginRoutine = null;
    }
}