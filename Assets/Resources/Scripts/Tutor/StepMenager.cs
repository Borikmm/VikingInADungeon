
using UnityEngine.Rendering.Universal;
using UnityEngine;
using System.Collections;
using TMPro;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using System;
using System.Threading;

public class StepMenager : MonoBehaviour
{
    [SerializeField] private GameObject _settings;



    [SerializeField] private Light2D _light2d;
    [SerializeField] private Light2D _light2d2;

    [SerializeField] private TMP_Text _text1;
    [SerializeField] private TMP_Text _text2;
    [SerializeField] private TMP_Text _text3;
    [SerializeField] private TMP_Text _text4;
    [SerializeField] private TMP_Text _text5;
    [SerializeField] private TMP_Text _text6;
    [SerializeField] private TMP_Text _text7;
    [SerializeField] private TMP_Text _text8;
    [SerializeField] private TMP_Text _text9;
    [SerializeField] private TMP_Text _text10;


    private CanvasGroup _canvasGroup;
    private bool _isRunning = true;


    [SerializeField] private List<GameObject> _positions;

    public async UniTask RunFirstStep(CancellationToken ct, PlayerViking player)
    {
        _isRunning = true; // Устанавливаем флаг перед началом
        try
        {
            await UniTask.Delay(2000, cancellationToken: ct);

            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.DOFade(1f, 1.5f);

            ChangeLightPosition(player.transform.position);

            StartCoroutine(LightLight()); // Корутина должна быть остановлена отдельно

            await UniTask.Delay(2000, cancellationToken: ct);

            _text1.DOFade(0f, 1.5f);

            await UniTask.Delay(1500, cancellationToken: ct);

            _text2.DOFade(1f, 1.5f);

            await UniTask.Delay(2500, cancellationToken: ct);

            _text2.DOFade(0f, 1.5f);
            await UniTask.Delay(2000, cancellationToken: ct);

            _text3.DOFade(1f, 1.5f);

            await UniTask.Delay(2500, cancellationToken: ct);

            _canvasGroup.DOFade(0f, 1.5f);

            StartCoroutine(UnLightLight()); // Корутина должна быть остановлена отдельно

            await UniTask.Delay(1500, cancellationToken: ct);
            _text3.enabled = false;

            ChangeLightPosition(_positions[3].transform.position);
        }
        catch (OperationCanceledException)
        {
            Debug.Log("ewdw");
            //StopAllCoroutines();
            //DOTween.KillAll();
            throw;
        }
        finally
        {
            _isRunning = false; // Сбрасываем флаг после завершения или отмены
        }
    }

    public async UniTask RunSecondStep()
    {
        await UniTask.Delay(1000);

        _text4.enabled = true;

        _canvasGroup.DOFade(1f, 1.5f);

        ChangeLightPosition(_positions[0].transform.position);

        StartCoroutine(LightLight());


        await UniTask.Delay(4000);

        _canvasGroup.DOFade(0f, 1.5f);

        StartCoroutine(UnLightLight());

        await UniTask.Delay(1500);
        _text4.enabled = false;

        ChangeLightPosition(_positions[3].transform.position);
    }

    public async UniTask RunThirdStep(Action spawnEnemy)
    {
        await UniTask.Delay(1000);

        _canvasGroup.DOFade(1f, 1.5f);


        await UniTask.Delay(2500);

        _text5.DOFade(1f, 1.5f);

        await UniTask.Delay(2500);

        _text5.DOFade(0f, 1.5f);

        await UniTask.Delay(500);

        _text6.DOFade(1f, 1.5f);

        ChangeLightPosition(_positions[1].transform.position);
        StartCoroutine(LightLight());

        spawnEnemy.Invoke();


        await UniTask.Delay(2000);
        _canvasGroup.DOFade(0f, 1.5f);

        StartCoroutine(UnLightLight());
        _text6.DOFade(0f, 1.5f);
        //await UniTask.Delay(1500);
        //_text4.enabled = false;

        ChangeLightPosition(_positions[3].transform.position);



    }

    public async UniTask RunFifthStep(Vector3 pos)
    {

        await UniTask.Delay(1000);

        _canvasGroup.DOFade(1f, 1.5f);

        _text7.DOFade(1f, 1.5f);

        await UniTask.Delay(2500);

        _text7.DOFade(0f, 1.5f);

        await UniTask.Delay(1500);

        _text8.DOFade(1f, 1.5f);

        await UniTask.Delay(2500);

        ChangeLightPosition(pos);
        StartCoroutine(LightLight());

        await UniTask.Delay(1000);
        _canvasGroup.DOFade(0f, 1.5f);

        StartCoroutine(UnLightLight());

        _text8.DOFade(0f, 1.5f);

        //await UniTask.Delay(1500);
        //_text4.enabled = false;

        ChangeLightPosition(_positions[3].transform.position);


    }

    public async UniTask RunSixthStep(PlayerViking player)
    {
        await UniTask.Delay(1000);

        _canvasGroup.DOFade(1f, 1.5f);

        _text9.DOFade(1f, 1.5f);

        await UniTask.Delay(2500);

        _text9.DOFade(0f, 1.5f);

        await UniTask.Delay(1500);

        _text10.DOFade(1f, 1.5f);

        await UniTask.Delay(1000);

        player.OnnMellieButton();
        ChangeLightPosition(player.MilleeButton.transform.position);
        StartCoroutine(LightLight());

        await UniTask.Delay(1500);
        _canvasGroup.DOFade(0f, 1.5f);

        StartCoroutine(UnLightLight());
        _text10.DOFade(0f, 1.5f);
        //await UniTask.Delay(1500);
        //_text4.enabled = false;

        ChangeLightPosition(_positions[3].transform.position);

    }



    private void ChangeLightPosition(Vector3 pos)
    {
        _light2d.gameObject.transform.position = pos;
        _light2d2.gameObject.transform.position = pos;
    }

    public IEnumerator LightLight()
    {
        var color = _light2d.color;
        color.a = 0;
        _light2d.color = color;

        while (color.a < 1f)
        {
            color.a += 0.1f;
            if (color.a <= 1)
                _light2d.color = color;

            if (_light2d2.intensity < 50)
                _light2d2.intensity += 5;


            yield return new WaitForSeconds(0.15f);
        }
        _light2d.color = color;
        
    }

    public IEnumerator UnLightLight()
    {
        var color = _light2d.color;

        while (color.a > 0)
        {
            color.a -= 0.1f;

            if (color.a >= 0)
                _light2d.color = color;

            if (_light2d2.intensity > 1)
                _light2d2.intensity -= 5;


            yield return new WaitForSeconds(0.15f);
        }
        _light2d2.intensity = 1;
        _light2d.color = color;
        
    }


}

