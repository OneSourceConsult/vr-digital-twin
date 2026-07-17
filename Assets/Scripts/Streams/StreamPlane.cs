using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class StreamPlane : MonoBehaviour
{
    [SerializeField] private GameObject streamPlane;
    [SerializeField] private Janus janus;

    [SerializeField] private GameObject streamInfo;
    [SerializeField] private Image _pfp;
    [SerializeField] private TextMeshProUGUI userName;

    [SerializeField] StreamsScriptableObject _streamStore;

    private User user;
    private bool streamActive = false;

    public User User
    {
        get
        {
            return user;
        }
        set
        {
            user = value;

            if (user == null)
            {
                Debug.LogWarning("StreamPlane.User: user é null");
                return;
            }

            if (userName != null)
            {
                userName.text = user.name;
            }

            string url = user?.data_configs?.pfp?.url;
            if (!string.IsNullOrEmpty(url))
            {
                StartCoroutine(UsersController.FetchUserPFP(url, (sprite) =>
                {
                    if (sprite != null && _pfp != null)
                    {
                        _pfp.sprite = sprite;
                    }
                }));
            }
        }
    }

    void Start()
    {

    }

    void Update()
    {

    }

    public void StartStream()
    {
        if (_streamStore.ActiveStreamId != 0)
        {
            janus.StreamId = _streamStore.ActiveStreamId;
        }
        if (_streamStore.ActiveUser != null)
        {
            User = _streamStore.ActiveUser;
            _streamStore.StartStream(_streamStore.ActiveUser, _streamStore.ActiveStreamId);
            streamInfo.SetActive(true);
            streamActive = true;
        }
    }

    public void ShowInfo()
    {
        if (user == null)
        {
            Debug.LogError("[StreamPlane] User is null");
            return;
        }
        streamInfo.SetActive(true);
        Debug.Log("[StreamPlane] Stream Info activated");
    }

    public void HideInfo()
    {
        if (user == null || streamActive) { return; }
        streamInfo.SetActive(false);
    }

    public void Detach()
    {
        Debug.Log("---------- DETACH STREAM ----------");
        if (streamPlane == null || janus == null)
        {
            Debug.LogError($"Error getting required elements, streamPlane: {streamPlane}, janus: {janus}");
            return;
        }

        ulong streamId = janus.StreamId;
        GameObject streamGO = Instantiate(streamPlane);
        streamGO.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 8f), Quaternion.Euler(-90f, 0f, 0f));
        streamGO.transform.localScale = new Vector3(10f, 10f, 10f);
        if (!streamGO.TryGetComponent(out DetachableStream detachableStream))
        {
            Debug.LogError($"Error getting component Janus");
            Destroy(streamGO);
            return;
        }
        detachableStream.SetStream(User, streamId);
    }
}