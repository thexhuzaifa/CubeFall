using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{

    public GameObject gameoverUI,pauseBtn,pauseUI;
    public Text timerTxt;

    public Text endScoreTxt;

    public int a = 0;

    public AudioSource backgroundMusic;
    public AudioSource glass, land, ouch;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }


    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
      
    }

    public void restart(){

       // if (a == 0)
       // {
            gameoverUI.SetActive(false);
            //GameObject.Find("intads").GetComponent<interestitialAds>().showAds();
       // }        

       // if (a == 1)
       // {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
       // }            
     
    }

    public void home(){
        
             gameoverUI.SetActive(false);    
             Time.timeScale = 1;          
             SceneManager.LoadScene(0);      

    }

    public void exxit(){
        Application.Quit();
    }

    public void homee()
    {
        SceneManager.LoadScene(0);
    }

    public void Play(){
        SceneManager.LoadScene(1);
    }

    public void paused(){
        pauseBtn.SetActive(false);
        pauseUI.SetActive(true);
        AudioListener.volume = 0;
        Time.timeScale=0;
    }

    public void resume(){
        
        pauseUI.SetActive(false);
        AudioListener.volume = 1;

        StartCoroutine(wait1());
            
    }

    IEnumerator wait1(){   
        timerTxt.gameObject.SetActive(true);
              
        timerTxt.text="3";
        yield return new WaitForSecondsRealtime(1f);
        timerTxt.text="2";
        yield return new WaitForSecondsRealtime(1f);
        timerTxt.text="1";
        yield return new WaitForSecondsRealtime(1f);
        pauseBtn.SetActive(true);
        timerTxt.gameObject.SetActive(false);

        Time.timeScale = 1;
    }

    public void endScore(int score)
    {
        endScoreTxt.text = "Score: " + score;
    }

    public void MusicOn()
    {
        if (Home.Musicmuted)
        {
            backgroundMusic.volume = 0;
        }
        else
        {
            backgroundMusic.volume = 1;
        }
    }

    public void SoundOn()
    {
        if (Home.Soundmuted)
        {
            glass.volume = 0;
            land.volume = 0;
            ouch.volume = 0;
        }
        else
        {
            glass.volume = 1;
            land.volume = 1;
            ouch.volume = 1;
        }
    }

}
