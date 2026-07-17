using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;
public class UserListItem : MonoBehaviour
{
    private Sprite PFPSprite;
    private User User { get; set; }
    private ulong _streamId;
    private UserListing _userListing;
    [SerializeField] private Toggle _toggle;
    [SerializeField] private Image _pfp;
    [SerializeField] private TextMeshProUGUI _userName;
    [SerializeField] private Boolean _toggleSensors = false;
    [SerializeField] private Boolean _toggleStream = false;
    [SerializeField] private UserStreamsListing _userStreamsListing;
    [SerializeField] private StreamsScriptableObject _streamsStore;
    void Awake()
    {
        Toggle toggle = GetComponent<Toggle>();
        toggle.group = GetComponentInParent<ToggleGroup>();
    }
    void Start()
    {
        _userListing = FindObjectOfType<UserListing>();
    }
    private void OnEnable()
    {
        _toggle.onValueChanged.AddListener(OnToggleChanged);
        if (_toggleStream)
            _streamsStore.activeStreamUpdatedEvent.AddListener(HandleNewActiveStream);
    }
    private void OnDisable()
    {
        _toggle.onValueChanged.RemoveListener(OnToggleChanged);
        if (_toggleStream)
            _streamsStore.activeStreamUpdatedEvent.RemoveListener(HandleNewActiveStream);
    }
    private void HandleNewActiveStream(ulong streamId)
    {
        if (_toggle == null) return;
        if (_streamId == 0) return;
        _toggle.isOn = streamId == _streamId;
    }
    private void OnToggleChanged(bool value)
    {
        if (!value) return;
        if (_toggleStream)
        {
            _streamsStore.StartStream(User, _streamId);
            return;
        }
        if (_toggleSensors)
        {
            _userListing.ShowUser(User);
        }
    }
    public void SetUser(User user)
    {
        User = user;
        _userName.text = User.name;
        if (user.streams.Count > 0)
        {
            _streamId = user.streams[0].stream_id;
        }
        string url = User?.data_configs?.pfp?.url;
        StartCoroutine(UsersController.FetchUserPFP(url, (sprite) =>
        {
            PFPSprite = sprite;
            _pfp.sprite = PFPSprite;
        }));
    }
}