using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

[Serializable]
public class TelemetryData
{
    public float cpuTemperature;
    public int gpuLoad;
    public int fanRpm;
    public string status;
    public string serverTime;
}

[Serializable]
public class LabReportData
{
    public string studentId;
    public string userName;
    public string sceneName;
    public float executionTimeSeconds;
    public int errorsCount;
    public string completedAt;
    public string result;
}

public class Lab5NetworkManager : MonoBehaviour
{
    [Header("REST API")]
    [SerializeField] private string serverUrl =
        "http://127.0.0.1:8000";

    [Header("Report")]
    [SerializeField] private string studentId = "IK-33_Garan_Ivan";
    [SerializeField] private TMP_InputField userNameInput;
    [SerializeField] private TMP_Text reportStatusText;

    [Header("Telemetry UI")]
    [SerializeField] private TMP_Text cpuText;
    [SerializeField] private TMP_Text gpuText;
    [SerializeField] private TMP_Text fanText;
    [SerializeField] private TMP_Text systemStatusText;
    [SerializeField] private TMP_Text serverTimeText;
    [SerializeField] private TMP_Text networkStatusText;

    private float sessionStartTime;
    private int errorsCount;

    private void Awake()
    {
        sessionStartTime = Time.realtimeSinceStartup;
        errorsCount = 0;
    }

    public void RefreshTelemetry()
    {
        StartCoroutine(GetTelemetry());
    }

    public void SendReport()
    {
        StartCoroutine(PostReport());
    }

    public void RegisterError()
    {
        errorsCount++;
        Debug.Log($"Кількість помилок: {errorsCount}");
    }

    private IEnumerator GetTelemetry()
    {
        SetNetworkStatus("Завантаження...", Color.yellow);

        using UnityWebRequest request =
            UnityWebRequest.Get(serverUrl + "/api/status");

        request.timeout = 5;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            SetNetworkStatus(
                "Помилка: " + request.error,
                Color.red
            );

            yield break;
        }

        try
        {
            TelemetryData data = JsonUtility.FromJson<TelemetryData>(
                request.downloadHandler.text
            );

            cpuText.text =
                $"Температура CPU: {data.cpuTemperature:F1} °C";

            gpuText.text =
                $"Завантаження GPU: {data.gpuLoad}%";

            fanText.text =
                $"Швидкість вентилятора: {data.fanRpm} RPM";

            systemStatusText.text =
                $"Стан системи: {data.status}";

            serverTimeText.text =
                $"Час сервера: {data.serverTime}";

            SetNetworkStatus(
                "Дані успішно отримано",
                Color.green
            );
        }
        catch (Exception exception)
        {
            SetNetworkStatus(
                "Помилка JSON: " + exception.Message,
                Color.red
            );
        }
    }

    private IEnumerator PostReport()
    {
        SetReportStatus("Відправлення звіту...", Color.yellow);

        string userName = "Не вказано";

        if (userNameInput != null &&
            !string.IsNullOrWhiteSpace(userNameInput.text))
        {
            userName = userNameInput.text;
        }

        LabReportData report = new LabReportData
        {
            studentId = studentId,
            userName = userName,
            sceneName = SceneManager.GetActiveScene().name,
            executionTimeSeconds =
                Time.realtimeSinceStartup - sessionStartTime,
            errorsCount = errorsCount,
            completedAt =
                DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
            result = "PC assembly completed"
        };

        string json = JsonUtility.ToJson(report, true);
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);

        using UnityWebRequest request = new UnityWebRequest(
            serverUrl + "/api/reports",
            UnityWebRequest.kHttpVerbPOST
        );

        request.uploadHandler = new UploadHandlerRaw(jsonBytes);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 5;

        Debug.Log("Відправляється JSON:\n" + json);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            SetReportStatus(
                "Помилка відправлення: " + request.error,
                Color.red
            );

            yield break;
        }

        SetReportStatus(
            "Звіт успішно відправлено",
            Color.green
        );

        Debug.Log("Відповідь сервера: " +
                  request.downloadHandler.text);
    }

    private void SetNetworkStatus(string message, Color color)
    {
        networkStatusText.text = message;
        networkStatusText.color = color;
        Debug.Log(message);
    }

    private void SetReportStatus(string message, Color color)
    {
        reportStatusText.text = message;
        reportStatusText.color = color;
        Debug.Log(message);
    }
}