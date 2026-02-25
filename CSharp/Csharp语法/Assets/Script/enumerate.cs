using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class enumerate : MonoBehaviour
{
    enum Test
    {
        One = 10,
        Two,
        Three,
    }

    // Start is called before the first frame update
    void Start()
    {
        Debug.Log((int)Test.One);
        Debug.Log((int)Test.Two);
        Debug.Log("-------------");
        Debug.Log(Test.One);
        Debug.Log(Test.One.ToString());
        Debug.Log("-------------");
        Debug.Log((Test)12);
        Debug.Log((Test)15); // 这个不会报错，会输出原值。
        Debug.Log("-------------");
        Test test = (Test)Enum.Parse(typeof(Test),"Three");
        Debug.Log(test);

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
