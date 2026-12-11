using UnityEngine;

public class Garment : MonoBehaviour
{
    [Header("Garment Metadata")]
    public string garmentID;
    public string garmentName;
    public string color;        // e.g., "White", "Black", "Red", "Light"
    public string material;     // e.g., "Cotton", "Denim", "Silk", "Wool"
    public int washTemp = 40;   // recommended wash temperature in Celsius
    public string category = "Shirt"; // e.g., "T-Shirt", "Sweater", "Shirt"
    
    [Header("Live Status")]
    public string currentStatus = "Closet"; // "Closet", "Wearing", "Basket", "Washer"
}