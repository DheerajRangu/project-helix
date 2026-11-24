using UnityEngine;

namespace HelixCity
{
    public sealed class DistrictAmbience : MonoBehaviour
    {
        public Transform listener;
        public AudioClip[] districtBeds;
        public AudioSource first, second;
        AudioSource current, outgoing;
        int district=-1;
        float nextCheck, blend=1;

        void Update()
        {
            if(listener && Time.unscaledTime>=nextCheck)
            {
                nextCheck=Time.unscaledTime+.8f;
                int candidate=UrbanSubdivision.DistrictAt(MetroPlan.Flat(listener.position));
                if(candidate!=district && blend>=1 && districtBeds[candidate])
                {
                    district=candidate;
                    outgoing=current;
                    current=current==first?second:first;
                    current.clip=districtBeds[candidate];
                    current.volume=0;
                    current.Play();
                    blend=0;
                }
            }
            if(!current || blend>=1) return;
            blend=Mathf.MoveTowards(blend,1,Time.unscaledDeltaTime*.5f);
            current.volume=.21f*blend;
            if(!outgoing) return;
            outgoing.volume=.21f*(1-blend);
            if(blend>=1) outgoing.Stop();
        }
    }
}
