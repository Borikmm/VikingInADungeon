using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


public class SimpleMapModel : MapModel
{
    public SimpleMapModel(MapView mapView, int x, int y, float cellSize, float cellDist, Dictionary<string, BaseEntityAsset> spawnEntitys) : base(mapView, x, y, cellSize, cellDist, spawnEntitys)
    {
    }
}

