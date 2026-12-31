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

        if (count == 3)
        {
            count = 0;
            GameObject.Find("Ads").GetComponent<Ads>().ShowInterstitialAd();
        }
        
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
