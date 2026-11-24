using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace HelixCity
{
    [Serializable] public sealed class SectorReference { public string scene; public Vector3 center; }
    public sealed class ChunkStreamingController : MonoBehaviour
    {
        public SectorReference[] sectors;
        public Transform player;
        public WorldConfiguration configuration;
        public int loaded;
        IEnumerator Start()
        {
            // One operation at a time bounds scene activation work; all ground remains in Bootstrap.
            while(true)
            {
                loaded=0;
                foreach(var sector in sectors)
                {
                    var scene=SceneManager.GetSceneByName(sector.scene);
                    bool active=scene.IsValid() && scene.isLoaded;
                    if(active) loaded++;
                    var flat=player.position-sector.center; flat.y=0;
                    var controller=player.GetComponent<CharacterController>();
                    Vector3 predicted=player.position+(controller?controller.velocity:Vector3.zero)*2;
                    predicted.y=0;
                    float distance=Mathf.Min(flat.magnitude,Vector3.Distance(predicted,sector.center));
                    if(!active && distance<configuration.loadDistance)
                        yield return SceneManager.LoadSceneAsync(sector.scene,LoadSceneMode.Additive);
                    else if(active && distance>Mathf.Max(configuration.unloadDistance,configuration.loadDistance+50))
                        yield return SceneManager.UnloadSceneAsync(scene);
                    yield return null;
                }
                yield return new WaitForSeconds(.2f);
            }
        }
    }
}
