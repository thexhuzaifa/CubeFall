using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Mainplayer : MonoBehaviour
{

    Rigidbody2D rigi;
    public float move_speed = 3f;

    Text ScoreTxt;
    int scoreCount = 0;

    Text HighScoreTxt;
    int HighScoreCount = 0;

    public GameObject gameOverUI;

    int move;

    public AudioSource land, hit, glass;

    public GameObject hitParticles;

    public static int count = 0;

    // Guards so one death counts once, and the rewarded revive is used at most once per run.
    bool isDead;
    bool usedRevive;
    float invulnerableUntil;

    // Start is called before the first frame update
    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
        ScoreTxt = GameObject.Find("scoreText").GetComponent<Text>();

        //HighScoreTxt = GameObject.Find("HighscoreText").GetComponent<Text>();

        HighScoreCount = PlayerPrefs.GetInt("highscore");
        //HighScoreTxt.text = "High Score: " + HighScoreCount;
    }

    // Update is called once per frame
    void Update()
    {
        if (move > 0)
        {
            rigi.linearVelocity = new Vector2(move_speed, rigi.linearVelocity.y);
        }

        if (move < 0)
        {
            rigi.linearVelocity = new Vector2(-move_speed, rigi.linearVelocity.y);
        }        

    }

    public void change_speed(float speed)
    {
        rigi.linearVelocity = new Vector2(speed, rigi.linearVelocity.y);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "topspike")
        {
            hit.Play();
            GameOver();
        }
    }

    public void ScoreSystem()
    {
        scoreCount++;

        if (scoreCount > HighScoreCount)
        {
            PlayerPrefs.SetInt("highscore", scoreCount);
            //HighScoreTxt.text = "High Score:" + scoreCount;
        }

        ScoreTxt.text = ("Score: " + scoreCount);
    }

    public void GameOver()
    {
        // Spike, top spike and the bottom bound can all fire in the same moment.
        if (isDead || Time.time < invulnerableUntil) return;
        isDead = true;

        count++;

        FirebaseLeaderboard.Instance.SubmitScore((scoreCount));
        GameObject.Find("GameManagerScript").GetComponent<GameManager>().endScore(scoreCount);

        Color colors = this.GetComponent<SpriteRenderer>().color;
        colors.a = 0f;
        this.GetComponent<SpriteRenderer>().color = colors;

        StartCoroutine(gameOverwait());
        Instantiate(hitParticles, new Vector3(transform.position.x, transform.position.y,
            -3), Quaternion.identity);
       
    }

    IEnumerator gameOverwait()
    {
        yield return new WaitForSeconds(0.5f);
        
        gameOverUI.SetActive(true);
        Time.timeScale = 0;

        // Once per run: "Continue (Watch Ad)" revives the player after a rewarded ad.
        if (!usedRevive)
            RewardedContinueButton.Offer(gameOverUI, "restart", Revive);

        // Interstitial on the game over screen (frequency and cooldown in AdsConfig).
        AdsManager.OnGameOver();
        
    }

    // Rewarded revive: put the player back on a safe platform and keep the score.
    void Revive()
    {
        usedRevive = true;

        Vector3 safe = new Vector3(0f, 0f, transform.position.z);
        float best = float.MaxValue;
        foreach (var p in FindObjectsByType<Platforms>(FindObjectsSortMode.None))
        {
            if (!p.gameObject.activeInHierarchy || p.is_spike || p.is_crack) continue;
            float y = p.transform.position.y;
            if (y < -5f || y > 2.5f) continue;          // not too close to the top spikes or the bottom
            float score = Mathf.Abs(y + 1f);            // prefer platforms a bit below the middle
            if (score < best)
            {
                best = score;
                safe = new Vector3(p.transform.position.x, y + 0.7f, transform.position.z);
            }
        }

        transform.position = safe;
        rigi.linearVelocity = Vector2.zero;
        move = 0;

        Color colors = GetComponent<SpriteRenderer>().color;
        colors.a = 1f;
        GetComponent<SpriteRenderer>().color = colors;

        var bounds = GetComponent<PlayerBounds>();
        if (bounds != null) bounds.ResetGameOver();

        isDead = false;
        invulnerableUntil = Time.time + 2f;   // a short grace period after coming back

        gameOverUI.SetActive(false);
        Time.timeScale = 1;
    }

    public void moveLeftDown()
    {
        move = -1;
    }

    public void moveRightDown()
    {
        move = 1;
    }

    public void moveLRUp()
    {
        move = 0;
    }

    public void platformLandSound()
    {
        land.Play();
    }

    public void BreakPlatformLandSound()
    {
        glass.Play();
    }

    public void hitSound()
    {
        hit.Play();
    }
}
