using UnityEngine;
using TMPro;

public class CookingTimer : MonoBehaviour
{


    public float timeRemaining = 60f;
    public bool isRunning = false;
    public TMP_Text timerText;
    private float initialTime;
    private AudioSource alarmSound;
    void Start()
    {
        alarmSound = GetComponent<AudioSource>();
        DisplayTime(timeRemaining);
        initialTime = timeRemaining;
       


    }
    void Update()
    {
        if (isRunning && timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            if (timeRemaining <= 0 )
            {
                timeRemaining = 0;
                isRunning = false;
                timerText.color = Color.red;
                alarmSound.Play();
            }
            DisplayTime(timeRemaining);
        }

    }
    public void DeleteTimer()
    {
        Destroy(transform.parent.gameObject);
    }
    void DisplayTime(float time)
    {
        int totalSeconds = Mathf.CeilToInt(time);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
    }
    public void StartTimer()
    {
        if (timeRemaining > 0)
        {
            isRunning = true;
        }

    }
    public void AdjustTime(int amount)
    {
        if (!isRunning) 
        {
            timeRemaining += amount;
            if (timeRemaining < 0)
            {
                timeRemaining = 0;
            }
            initialTime = timeRemaining;
            timerText.color = Color.white;
            alarmSound.Stop();
            DisplayTime(timeRemaining);
        }
    }
    public void PauseTimer()
    {
        isRunning = false;
    }
    public void ResetTimer()
    {
        isRunning = false;
        timeRemaining = initialTime;
        timerText.color = Color.white;
        alarmSound.Stop();
        DisplayTime(timeRemaining);
    }

}
