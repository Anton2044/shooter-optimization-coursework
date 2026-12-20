using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WalkSoundsManager : MonoBehaviour
{
    public PlayerScript player;

    public void PlayWalkSound()
    {
        player.soundMixManager_Walking.invokeClip(Random.Range(0,10));
        player.soundMixManager_Walking.invokeClipGlobal(Random.Range(0,10));
    }

    public void PlayRunSound()
    {
        player.soundMixManager_Walking.invokeClip(Random.Range(10, 20));
        player.soundMixManager_Walking.invokeClipGlobal(Random.Range(10, 20));
    }

    public void PlayJumpSound()
    {
        player.soundMixManager_Walking.invokeClip(20);
        player.soundMixManager_Walking.invokeClipGlobal(20);
    }
}
