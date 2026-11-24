using UnityEngine;

public static class WaterfrontDressing
{
    public static void Place(Transform parent, Material stone, Material steel, Material timber, Material leaf)
    {
        // Small waterfront furniture groups leave the pedestrian loop clear.
        for (int i = -3; i <= 3; i++)
        {
            Bench(parent, new Vector3(i * 44, 0, -195), steel, timber);
            Bench(parent, new Vector3(-120 + i * 10, .24f, -113), steel, timber);
        }
        for (int i = -9; i <= 9; i++)
        {
            float x = i * 21;
            HelixCity.Geometry.Box("Quay cap", parent, new Vector3(x,.18f,-198.7f), new Vector3(20.8f,.36f,1.2f), stone);
            HelixCity.Geometry.Box("Mooring post", parent, new Vector3(x,.54f,-197.5f), new Vector3(.35f,1.08f,.35f), steel);
        }
        for (int row = -1; row <= 1; row += 2)
        {
            for (int column = -1; column <= 1; column++)
            {
                var position = new Vector3(row * 31, .2f, column * 12 + 10);
                HelixCity.Geometry.Box("Plaza planter", parent, position + Vector3.up * .3f, new Vector3(3,.6f,7), stone);
                HelixCity.Geometry.Box("Low hedge", parent, position + Vector3.up * .7f, new Vector3(2.5f,.5f,6.4f), leaf);
            }
        }
    }

    static void Bench(Transform parent, Vector3 foot, Material steel, Material timber)
    {
        for (int leg = -1; leg <= 1; leg += 2)
            HelixCity.Geometry.Box("Bench leg", parent, foot + new Vector3(leg * .8f,.22f,0), new Vector3(.12f,.44f,.42f), steel);
        HelixCity.Geometry.Box("Seat", parent, foot + Vector3.up * .48f, new Vector3(2.1f,.1f,.52f), timber);
        HelixCity.Geometry.Box("Seat back", parent, foot + new Vector3(0,.77f,.23f), new Vector3(2.1f,.45f,.08f), timber);
    }
}
