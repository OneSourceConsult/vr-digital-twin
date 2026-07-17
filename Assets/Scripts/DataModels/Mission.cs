using System.Collections.Generic;
using System;
using Meta.WitAi.Utilities;
using UnityEngine.Rendering.Universal.Internal;

[System.Serializable]
public class Mission
{
    public int id;
    public string name;
    public string description;
    public MissionDataConfigs data_configs;
    public List<MissionTeam> teams;
    public Dictionary<int, FlightPlans> flightPlans;
    //public List<Mission> childs;

    override
    public string ToString()
    {
        string final_string = "";
        try
        {
            final_string = "Mission:\n" +
            $"id: {id}\n" +
            $"name: {name}\n" +
            $"description: {description}\n" +
            $"data_configs: {data_configs}\n" +
            $"teams: {teams}\n" +
            $"flightplans: \n" ;

            if (flightPlans != null)
            {
                foreach (KeyValuePair<int, FlightPlans> kvp in flightPlans)
                {
                    //final_string += $"flightplan_id: {kvp.Key} flightplans: {kvp.Value}";
                }
            }
            return final_string;
        }
        catch (Exception ex)
        {
            return $"{final_string}" +
                $"ERROR: {ex.Message}";
        }
    }
}

[System.Serializable]
public class MissionDataConfigs
{
    public string color;
    public string type;
    public double lat;
    public double lon;
    public float zoom;
    public string map_type;
    public string status;
    public MissionGeo geo;
    public List<Beacon> beacons_list;

    override
    public string ToString()
    {
        return "MissionDataConfig:\n" +
            $"color: {color}\n" +
            $"type: {type}\n" +
            $"lat: {lat}\n" +
            $"lon: {lon}\n" +
            $"zoom: {zoom}\n" +
            $"map_type: {map_type}\n" +
            $"staus: {status}\n" +
            $"geo: {geo}\n" +
            $"beacons_list: {beacons_list}\n";
    }
}

[System.Serializable]
public class MissionGeo
{
    public string type;
    public List<Feature> features;

    override
    public string ToString()
    {
        string final;
        final = $"type: {type}";

        foreach(Feature feature in features)
        {
            final += feature.ToString();
        }
        return final;
    }
}

[System.Serializable]
public class Feature
{
    public string type;
    public FeatureGeometry geometry;
    public FeatureProperties properties;

    override
    public string ToString()
    {
        return $"Feature\ntype: {type}" +
            $"geometry: {geometry}" +
            $"properties: {properties}";
    }
}

[System.Serializable]
public class FeatureProperties
{
    public string type;
    public double radius;

    override
    public string ToString()
    {
        return $"FeatureProperties\ntype: {type}\n" +
            $"radius: {radius}";
    }
}

[System.Serializable]
public class FeatureGeometry
{
    public string type;
    public List<double> coordinates;

    override
    public string ToString()
    {
        string final = $"FeatureGeometry\ntype: {type}";
        
        foreach(double value in coordinates)
        {
            final += value.ToString();
        }
        return final;
    }
}

[System.Serializable]
public class Beacon
{
    public double x;
    public double y;
    public string color;
    public string uuid;
    public string minor;
    public string major;
}

[System.Serializable]
public class MissionTeam
{
    public int team_id;
    public string name;
    public string description;

    override
    public string ToString()
    {
        return "Teams:\n" +
            $"team_id: {team_id}\n" +
            $"name: {name}\n" +
            $"description: {description}\n";
    }
}
