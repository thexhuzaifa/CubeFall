using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Home : MonoBehaviour
{
    public Button btn;    
    public static bool Musicmuted=false;
    public static bool Soundmuted=false;
    public GameObject musicOff;
    public GameObject soundOff;
    //public Text scoreTxt;
    //public GameObject leaderboardUI;
    public GameObject instructionUI;

    // Start is called before the first frame update
    void Start()
    {
        Time.timeScale = 1;
    }

    // Update is called once per frame
    void Update()
    {
        if(Musicmuted)
        {
            AudioListener.volume = 0;
            //GameManager.MusicOff();
            musicOff.SetActive(true);
        }
        else{
            AudioListener.volume = 1;
            //GameManager.MusicOn();
            musicOff.SetActive(false);
        }

        if (Soundmuted)
        {
           // AudioListener.volume = 0;
            //GameManager.MusicOff();
            soundOff.SetActive(true);
        }
        else
        {
            //AudioListener.volume = 1;
            //GameManager.MusicOn();
            soundOff.SetActive(false);
        }
    }

    public void exxit(){
        Application.Quit();
    }

    public void Play(){      
        SceneManager.LoadScene(1);
    }

    public void sound(){
        Musicmuted = !Musicmuted;
    }

    public void SoundEffect()
    {
        Soundmuted = !Soundmuted;
    }

    public void web(){
        Application.OpenURL("https://maudesgames.com/");
    }

  /*  public void Leaderboard()
    {
        leaderboardUI.SetActive(true);
        //StartCoroutine(wait());        
    }

   *//* IEnumerator wait()
    {
        scoreTxt.text = "Highscore: " + PlayerPrefs.GetInt("highscore");
        yield return new WaitForSeconds(3f);
        scoreTxt.text = " ";
    }*//*
    public void closeLeaderboard()
    {
        leaderboardUI.SetActive(false);
    }*/

    public void OpenInstruction()
    {
        instructionUI.SetActive(true);
    }

    public void CloseInstruction()
    {
        instructionUI.SetActive(false);
    }
}
