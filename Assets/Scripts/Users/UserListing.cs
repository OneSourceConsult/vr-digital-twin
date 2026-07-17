using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class UserListing : MonoBehaviour
{
    [SerializeField] private Transform _scrollViewContent;
    [SerializeField] private GameObject _userItemPrefab;
    [SerializeField] private UsersScriptableObject _usersStore;

    private static readonly Queue<Action> _executionQueue = new Queue<Action>();
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        lock (_executionQueue)
        {
            while (_executionQueue.Count > 0)
            {
                _executionQueue.Dequeue().Invoke();
            }
        }
    }

    private void OnEnable()
    {
        _usersStore.usersFetchedEvent.AddListener(HandleUsersFetched);

        if (_usersStore.Users != null && _usersStore.Users.Count > 0)
        {
            HandleUsersFetched(_usersStore.Users);
        }
    }

    private void OnDisable()
    {
        _usersStore.usersFetchedEvent.RemoveListener(HandleUsersFetched);
    }

    public void HandleUsersFetched(Dictionary<int, User> users)
    {
        lock (_executionQueue)
        {
            _executionQueue.Enqueue(() =>
            {
                UpdatedUsers(users);
            });
        }
    }

    public void UpdatedUsers(Dictionary<int, User> u)
    {
        try
        {
            Dictionary<int, User> users = u;
			foreach (var user in users.Values)
            {
                GameObject newUserItem = Instantiate(_userItemPrefab, _scrollViewContent);
                if (newUserItem.TryGetComponent(out UserListItem item))
                {
					item.SetUser(user);
                }
            }
        } catch (Exception ex)
        {
            Debug.LogError($"{MethodBase.GetCurrentMethod().Name} - Error updating list of users - {ex.Message}");
            return;
        }
    }

    internal void ShowUser(User user)
    {
        _usersStore.ShowUser(user);
    }
}
