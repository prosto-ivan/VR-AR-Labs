using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR;

public class InfoWindowSpatialAnchor : MonoBehaviour
{
    [SerializeField] private GameObject windowVisual;

    private const string AnchorKey = "Lab6_InfoWindowAnchor_UUID";

    private OVRSpatialAnchor anchor;
    private bool busy;
    private bool xrReady;

    private IEnumerator Start()
    {
        bool hasSavedAnchor = PlayerPrefs.HasKey(AnchorKey);

        if (hasSavedAnchor && windowVisual != null)
            windowVisual.SetActive(false);

        float deadline = Time.realtimeSinceStartup + 30f;

        while (!XRSettings.isDeviceActive)
        {
            if (Time.realtimeSinceStartup > deadline)
            {
                Debug.LogError("[InfoAnchor] XR не запустився за 30 секунд.");
                yield break;
            }

            yield return null;
        }

        xrReady = true;

        if (hasSavedAnchor)
            LoadSavedAnchor();
        else
            Debug.Log("[InfoAnchor] Розмісти вікно та виконай Create And Save Anchor.");
    }

    [ContextMenu("Create And Save Anchor")]
    public async void CreateAndSaveAnchor()
    {
        if (!Application.isPlaying || !xrReady || busy)
            return;

        if (PlayerPrefs.HasKey(AnchorKey))
        {
            Debug.LogWarning("[InfoAnchor] Якір уже збережений. Перезапусти сцену для завантаження.");
            return;
        }

        busy = true;

        try
        {
            if (anchor == null)
                anchor = gameObject.AddComponent<OVRSpatialAnchor>();

            if (!await WaitForAnchorReady())
            {
                if (this != null)
                    Debug.LogError("[InfoAnchor] Не вдалося створити або локалізувати якір.");

                return;
            }

            var result = await anchor.SaveAnchorAsync();

            if (this == null)
                return;

            if (!result.Success)
            {
                Debug.LogError($"[InfoAnchor] Помилка збереження: {result.Status}");
                return;
            }

            PlayerPrefs.SetString(AnchorKey, anchor.Uuid.ToString());
            PlayerPrefs.Save();

            Debug.Log($"[InfoAnchor] SAVED UUID: {anchor.Uuid}");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            busy = false;
        }
    }

    private async void LoadSavedAnchor()
    {
        busy = true;

        try
        {
            if (!Guid.TryParse(PlayerPrefs.GetString(AnchorKey), out Guid uuid))
            {
                Debug.LogError("[InfoAnchor] Некоректний збережений UUID.");
                return;
            }

            var anchors = new List<OVRSpatialAnchor.UnboundAnchor>();

            var result = await OVRSpatialAnchor.LoadUnboundAnchorsAsync(
                new[] { uuid }, anchors);

            if (this == null)
                return;

            if (!result.Success || anchors.Count == 0)
            {
                Debug.LogError(
                    $"[InfoAnchor] Якір не завантажено: {result.Status}. " +
                    "Збережений UUID залишено для повторної спроби.");
                return;
            }

            var unboundAnchor = anchors[0];

            if (!await unboundAnchor.LocalizeAsync())
            {
                Debug.LogError("[InfoAnchor] Не вдалося локалізувати якір.");
                return;
            }

            if (this == null)
                return;

            anchor = gameObject.AddComponent<OVRSpatialAnchor>();

            // Прив'язуємо в тому самому кадрі, коли додали компонент.
            unboundAnchor.BindTo(anchor);

            if (!await WaitForAnchorReady())
                return;

            if (windowVisual != null)
                windowVisual.SetActive(true);

            Debug.Log($"[InfoAnchor] RESTORED UUID: {anchor.Uuid}");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            busy = false;
        }
    }

    private async Task<bool> WaitForAnchorReady()
    {
        float deadline = Time.realtimeSinceStartup + 20f;

        while (this != null && anchor != null && Application.isPlaying)
        {
            if (anchor.Created && anchor.Localized)
                return true;

            if (Time.realtimeSinceStartup > deadline)
                return false;

            await Task.Yield();
        }

        return false;
    }
}