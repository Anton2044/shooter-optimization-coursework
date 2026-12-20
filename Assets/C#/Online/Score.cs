using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Score : MonoBehaviour
{
    [SerializeField] public List<Sector> sectors;

    [SerializeField] public float redTeamScoreConst = 200;
    [SerializeField] public float blueTeamScoreConst = 200;
    [SerializeField] public float redTeamScore;
    [SerializeField] public float blueTeamScore;

    [SerializeField] public Text TextRed;
    [SerializeField] public Text TextBlue;

    [SerializeField] public Scrollbar scrollbarRed;
    [SerializeField] public Scrollbar scrollbarBlue;

    public float decreasingTimeConst = 5;
    [Range(0f, 5f)]
    public float decreasingTime; 

    void Start()
    {
        decreasingTime = decreasingTimeConst;
        redTeamScore = redTeamScoreConst;
        blueTeamScore = blueTeamScoreConst;
    }

    void Update()
    {
        decreasingTime -= Time.deltaTime;
        if (decreasingTime <= 0)
        {
            decreasingTime = decreasingTimeConst;
            foreach (var i in sectors)
            {
                if (i.teamBalance == 1)
                {
                    redTeamScore++;
                }
                if (i.teamBalance == -1)
                {
                    blueTeamScore--;
                }
            }
            TextRed.text = redTeamScore.ToString();
            TextBlue.text = blueTeamScore.ToString();
            scrollbarRed.size = redTeamScore / redTeamScoreConst;
            scrollbarBlue.size = blueTeamScore / blueTeamScoreConst;
        }
    }
}
