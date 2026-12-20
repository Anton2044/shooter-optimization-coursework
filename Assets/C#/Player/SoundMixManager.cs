using Mirror;
using System.Collections.Generic;
using UnityEngine;

public class SoundMixManager : NetworkBehaviour
{
    public AudioSource AudioSource;
    public List<AudioClip> clipList;

    [ClientRpc]
    public void invokeClip(int count)
    {
        if (isLocalPlayer)
        {
            AudioSource.PlayOneShot(clipList[count]);
        }
    }

    [ClientRpc]
    public void invokeClipGlobal(int count)
    {
        if (!isLocalPlayer)
        {
            AudioSource.spatialBlend = 1;
            AudioSource.volume = 0.4f;
            AudioSource.PlayOneShot(clipList[count]);
        }
    }
}
