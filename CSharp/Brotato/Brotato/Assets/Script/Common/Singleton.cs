using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

//单例

public class Singleton<T>
{
    private static readonly T instance = Activator.CreateInstance<T>();

    public static T Instance
    {
        get
        {
            return instance;
        }
    }

    //初始化
    public virtual void Init()
    {

    }

    public virtual void Update(float dt)
    {

    }
}