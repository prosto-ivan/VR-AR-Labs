using System.Collections;
using UnityEngine;

public class RestorePartsAfterMRSpawn : MonoBehaviour
{
    [SerializeField] private Transform[] parts;

    private Vector3[] savedLocalPositions;
    private Quaternion[] savedLocalRotations;
    private Rigidbody[] rigidbodies;

    private void Awake()
    {
        savedLocalPositions = new Vector3[parts.Length];
        savedLocalRotations = new Quaternion[parts.Length];
        rigidbodies = new Rigidbody[parts.Length];

        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null)
                continue;

            savedLocalPositions[i] = parts[i].localPosition;
            savedLocalRotations[i] = parts[i].localRotation;

            rigidbodies[i] = parts[i].GetComponent<Rigidbody>();

            if (rigidbodies[i] != null)
            {
                rigidbodies[i].useGravity = false;
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].linearVelocity = Vector3.zero;
                rigidbodies[i].angularVelocity = Vector3.zero;
            }
        }
    }

    private IEnumerator Start()
    {
        // Чекаємо, поки MRUK та Prefab Spawner розмістять весь ПК
        yield return null;
        yield return new WaitForFixedUpdate();

        RestoreParts();

        // Повторна фіксація після синхронізації фізики
        yield return null;
        RestoreParts();
    }

    private void RestoreParts()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null)
                continue;

            parts[i].localPosition = savedLocalPositions[i];
            parts[i].localRotation = savedLocalRotations[i];

            if (rigidbodies[i] != null)
            {
                rigidbodies[i].position = parts[i].position;
                rigidbodies[i].rotation = parts[i].rotation;
                rigidbodies[i].linearVelocity = Vector3.zero;
                rigidbodies[i].angularVelocity = Vector3.zero;
            }
        }

        Physics.SyncTransforms();
    }
}