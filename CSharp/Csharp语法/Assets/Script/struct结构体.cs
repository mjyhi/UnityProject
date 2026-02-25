using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
* 结构体的默认无参构造函数，不可以显示声明，但是你可以写有参构造函数 
*/

public class NewBehaviourScript : MonoBehaviour
{
    struct MyStruct
    {
        public string strName;
        public void showName()
        {
            Debug.Log(strName);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        MyStruct mystruct1 = new MyStruct();
        mystruct1.strName = "mystruct1";
        mystruct1.showName();

        MyStruct mystruct2 = new MyStruct();
        mystruct2.strName = "mystruct2";
        mystruct2.showName();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
