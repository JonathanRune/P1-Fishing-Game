using System;

[Serializable]
public class FishData
{
    public string ID;
    public float Weight;
    public float Price;

    public FishData(string id, float weight, float price)
    {
        ID = id;
        Weight = weight;
        Price = price;
    }
}