using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HelixCity
{
    [Serializable]
    public sealed class SectorReference
    {
        public string scene;
        public Vector3 center;
        public GameObject proxy;
    }

    public sealed class ChunkStreamingController : MonoBehaviour
    {
        public SectorReference[] sectors;
        public Transform player;
        public WorldConfiguration configuration;
        public int loaded;
        public float lastLoadMilliseconds;
        CharacterController motor;

        IEnumerator Start()
        {
            motor = player.GetComponent<CharacterController>();
            // Near detail enters one scene at a time. Terrain, transport and proxies stay resident.
            while (true)
            {
                SectorReference nearest = null, farthest = null;
                float nearestDistance = float.PositiveInfinity, farthestDistance = float.NegativeInfinity;
                Vector3 current = player.position;
                Vector3 predicted = current + (motor ? motor.velocity : Vector3.zero) * 2.5f;
                current.y = predicted.y = 0;
                loaded = 0;
                foreach (var sector in sectors)
                {
                    bool active = SceneManager.GetSceneByName(sector.scene).isLoaded;
                    if (active) loaded++;
                    if (sector.proxy && sector.proxy.activeSelf == active) sector.proxy.SetActive(!active);
                    float distance = Mathf.Min((current-sector.center).magnitude,(predicted-sector.center).magnitude);
                    float load = sector.proxy ? Mathf.Max(configuration.loadDistance, 305) : configuration.loadDistance;
                    float unload = Mathf.Max(configuration.unloadDistance, load + 50);
                    if (!active && distance < load && distance < nearestDistance)
                    {
                        nearest = sector;
                        nearestDistance = distance;
                    }
                    if (active && distance > unload && distance > farthestDistance)
                    {
                        farthest = sector;
                        farthestDistance = distance;
                    }
                }
                if (farthest != null)
                {
                    yield return SceneManager.UnloadSceneAsync(farthest.scene);
                    if (farthest.proxy) farthest.proxy.SetActive(true);
                }
                else if (nearest != null)
                {
                    float started = Time.realtimeSinceStartup;
                    yield return SceneManager.LoadSceneAsync(nearest.scene,LoadSceneMode.Additive);
                    lastLoadMilliseconds = (Time.realtimeSinceStartup-started)*1000;
                    if (nearest.proxy) nearest.proxy.SetActive(false);
                }
                else yield return new WaitForSeconds(.15f);
            }
        }
    }
}
