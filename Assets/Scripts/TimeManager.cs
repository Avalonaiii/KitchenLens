using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public GameObject timerPrefab;
    public Camera playerCamera;

    public void SpawnTimer()
    {
        Vector3 spawnPosition = playerCamera.transform.position
        + playerCamera.transform.forward * 0.6f;

        GameObject newTimer = Instantiate(
            timerPrefab,
            spawnPosition,
            playerCamera.transform.rotation
        );

        Canvas timerCanvas = newTimer.GetComponentInChildren<Canvas>();
        timerCanvas.worldCamera = playerCamera;
    }
}
