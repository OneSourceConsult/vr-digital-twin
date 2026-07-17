using Oculus.Platform.Models;
using System;
using UnityEngine;

public class MapMarker
{
    private const string MARKER_PREFIX = "Marker";

    private int _userId { get; }
    private Geo _userPosition { get; set; }
    public int UserID{ get { return _userId; } }
    public Geo UserPosition{ get; set; }
    public GameObject PinGameObject{ get; set; }


    public MapMarker(User user)
    {
        _userId = user.id;
        UserPosition = user.data_configs.portal.geo ?? new Geo();
        PinGameObject = new GameObject(MARKER_PREFIX + user.name);
    }

    public override string ToString()
    { 
        return $"User: {_userId} " + _userPosition.ToString();
    }

    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj))
            return true;

        if (obj is null || GetType() != obj.GetType())
            return false;

        var other = (MapMarker)obj;

        return Equals(_userPosition, other._userPosition) &&
               _userId == other._userId;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_userPosition, _userId);
    }
}
