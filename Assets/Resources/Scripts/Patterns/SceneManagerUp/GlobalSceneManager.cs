using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class GlobalSceneManager
{
    public static void ChangeScene(int sceneId)
    {
        SceneManager.LoadScene(sceneId);
    }


    public static IEnumerator AcynceLoadScene(int sceneId, Action codeWhatDo)
    {
        var acynceOper = SceneManager.LoadSceneAsync(sceneId);

        while (!acynceOper.isDone)
        {
            codeWhatDo.Invoke();
            yield return null;
        }
    }


}

