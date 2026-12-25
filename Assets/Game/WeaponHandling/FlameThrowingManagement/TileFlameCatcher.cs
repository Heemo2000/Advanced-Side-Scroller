using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Utilities.ObjectPoolHandling;

namespace Game.WeaponHandling.FlameThrowingManagement
{
    public class TileFlameCatcher : MonoBehaviour, IFlameCatchable
    {
        [SerializeField] private FlameTile _flamePrefab;
        [SerializeField] private Material _backupFlameMaterial;
        [Range(20, 50)]
        [SerializeField] private int _maxFireLimit = 25;
        [Range(0.01f, 0.3f)]
        [SerializeField] private float _beforeFlameUpdateInterval = 0.1f;
        [Range(0.1f, 0.5f)]
        [SerializeField] private float _beforeSpawnFireInterval = 0.2f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float _timeToReducePercent = 0.2f;
        [SerializeField] private TileFlameCatchData[] _flameCatchData;
        
        private Tilemap _worldTilemap;
        private Dictionary<Vector3Int, FlameTile> _flameDict;
        private ObjectPool<FlameTile> _fireObjectPool;
        private float _currentTime = 0.0f;
        private Dictionary<TileBase, TileFlameCatchData> _catchDataLookup;
        private List<Vector3Int> _flameKeysToRemove;
        private float _currentSpawnFireTime = 0.0f;
        private readonly Queue<Vector3Int> _pendingSpread = new Queue<Vector3Int>();

        private static readonly Vector3Int[] NeighbourOffsets =
        {
           Vector3Int.left, Vector3Int.right, Vector3Int.up, Vector3Int.down, 
           new Vector3Int(-1,1,0), new Vector3Int(1,1,0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0)
        };

        private void Awake()
        {
            _worldTilemap = GetComponent<Tilemap>();
            _flameDict = new Dictionary<Vector3Int, FlameTile>();
            _catchDataLookup = new Dictionary<TileBase, TileFlameCatchData>();
            _flameKeysToRemove = new List<Vector3Int>();
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            _fireObjectPool = new ObjectPool<FlameTile>(CreateTile, OnGetTile, OnReturnTile, OnDestroyTile, _maxFireLimit);
            _currentTime = 0.0f;

            foreach(var data in _flameCatchData)
            {
                _catchDataLookup.Add(data.originalTile, data);
            }
        }

        // Update is called once per frame
        void Update()
        {
            _currentTime += Time.deltaTime;
            if (_currentTime < _beforeFlameUpdateInterval) return;

            UpdateFlames();

            SpreadPendingFire();   // safe: we're done iterating
            RemoveTimeUpFlames();
            _currentTime = 0.0f;
        }

        public void SpawnFire(Vector3 endLinePosition, Vector3 hitPosition, Vector3 hitNormal, float maxFireRegionRadius)
        {
            /*if(_currentSpawnFireTime < _beforeSpawnFireInterval)
            {
                _currentSpawnFireTime += Time.deltaTime;
                return;
            }*/

            _currentSpawnFireTime = 0.0f;

            Vector3 internalPosition = hitPosition - hitNormal * _worldTilemap.cellSize.y / 2.0f;
            Vector3Int tilePosition = _worldTilemap.WorldToCell(internalPosition);

            BoundsInt bounds = new BoundsInt(tilePosition, new Vector3Int(Mathf.RoundToInt(maxFireRegionRadius), 1, 1));
            TileBase[] block = _worldTilemap.GetTilesBlock(bounds);
            int index = 0;
            foreach (TileBase baseTile in block)
            {
                if(baseTile == null)
                {
                    index++;
                    continue;
                }

                int x = bounds.min.x + (index % bounds.size.x);
                int y = bounds.min.y + ((index / bounds.size.x) % bounds.size.y);
                int z = bounds.min.z + (index / (bounds.size.x * bounds.size.y));

                Vector3Int positionToPlaceFlameCell = new Vector3Int(x, y, z);

                if (!_catchDataLookup.ContainsKey(baseTile))
                {
                    if(_flameDict.ContainsKey(positionToPlaceFlameCell))
                    {
                        _flameDict[positionToPlaceFlameCell].ModifyFire(_timeToReducePercent);
                    }
                    index++;
                    continue;
                }

                TileFlameCatchData data = _catchDataLookup[baseTile];

                Vector3 positionToPlaceFlame = _worldTilemap.GetCellCenterWorld(positionToPlaceFlameCell);
                                                          

                if (!_flameDict.ContainsKey(positionToPlaceFlameCell))
                {
                    FlameTile flameTile = _fireObjectPool.Get();
                    if(flameTile != null)
                    {
                        flameTile.transform.position = positionToPlaceFlame;
                        _flameDict.Add(positionToPlaceFlameCell, flameTile);
                        flameTile.Setup(data.burnTime, data.maxFirePercent, data.burnCurve, (data.flameMaterial == null) ? _backupFlameMaterial : data.flameMaterial, () => 
                        {
                           _worldTilemap.SetTile(positionToPlaceFlameCell, data.burntTile);
                           SpreadFireInNeighbouringCells(positionToPlaceFlameCell);
                        });
                    }
                    
                }
                index++;
            }
        }

        private void UpdateFlames()
        {
            foreach(FlameTile flame in _flameDict.Values)
            {
                flame.UpdateFlame();
            }
        }

        private void RemoveTimeUpFlames()
        {
            _flameKeysToRemove.Clear();
            foreach (var pair in _flameDict)
            {
                Vector3Int position = pair.Key;
                FlameTile flameTile = pair.Value;

                if(flameTile.CurrentElapsedTime >= flameTile.BurnTime)
                {
                    _flameKeysToRemove.Add(position);
                }
            }

            foreach(var position in _flameKeysToRemove)
            {
                _fireObjectPool.ReturnToPool(_flameDict[position]);
                _flameDict.Remove(position);
            }
        }

        private FlameTile CreateTile()
        {
            FlameTile tile = Instantiate(_flamePrefab);
            tile.gameObject.SetActive(false);
            return tile;
        }

        private void OnGetTile(FlameTile tile)
        {
            tile.gameObject.SetActive(true);
        }

        private void OnReturnTile(FlameTile tile)
        {
            tile.gameObject.SetActive(false);
        }

        private void OnDestroyTile(FlameTile tile)
        {
            Destroy(tile.gameObject);
        }

        private void SpreadFireInNeighbouringCells(Vector3Int currentPosition)
        {
            _pendingSpread.Enqueue(currentPosition);
        }

        private void TryIgnite(Vector3Int cell)
        {
            if (_flameDict.ContainsKey(cell)) return;

            TileBase tile = _worldTilemap.GetTile(cell);
            if (tile == null || !_catchDataLookup.TryGetValue(tile, out TileFlameCatchData data)) return;

            FlameTile flame = _fireObjectPool.Get();
            if (flame == null) return; // fire limit reached

            flame.transform.position = _worldTilemap.GetCellCenterWorld(cell);
            _flameDict.Add(cell, flame);

            flame.Setup(data.burnTime, data.maxFirePercent, data.burnCurve, _backupFlameMaterial, () =>
            {
                _worldTilemap.SetTile(cell, data.burntTile);
                SpreadFireInNeighbouringCells(cell);
            });
        }

        private void SpreadPendingFire()
        {
            while (_pendingSpread.Count > 0)
            {
                Vector3Int cell = _pendingSpread.Dequeue();

                foreach (Vector3Int offset in NeighbourOffsets)
                {
                    TryIgnite(cell + offset);
                }
            }
        }

    }
}
