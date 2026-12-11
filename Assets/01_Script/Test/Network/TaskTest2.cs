using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class TaskTest2 : MonoBehaviour
{
    public Transform Cube;


    private void Start()
    {
        // Debug.Log("1. 주문 받기");
        // MakeCoffee();
        // Debug.Log("3. 다음 손님 받기");

        Debug.Log("카페에 오신 것을 환영합니다.");
    }

    private async void Update()
    {
        Cube.Rotate(new Vector3(0f, 0f, 90f * Time.deltaTime));

        if (Pointer.current.press.wasPressedThisFrame)
        {
            // Task: '비동기로 실행할 작업(함수)'을 나타내는 클래스
            // Task    - 반환 값이 없는 작업
            // Task<T> - T를 반환하는 작업

            // 태스크 실행 방식 1
            // Task<long> task1 = new Task<long>(MakeCoffee);
            // task1.Start(); // 실행을 비동기로 한다. -> 미래에 완료될 내용
            // // 콜백 방식을 이용해 데이터를 받을 수도 있다.
            // task1.ContinueWith((Task<long> task) => { Debug.Log($"결과 값: {task.Result}"); });

            // 태스크 실행 방식 2
            // 태스크의 장점은 비동기 함수를 동기 함수처럼 쓸 수 있다는 것
            long result = await Task.Run(MakeCoffee);
            Debug.Log("---------------");
            Debug.Log(result);


            // Task의 장점
            // - 비동기 함수를 동기 함수처럼 실행할 수 있다.
            // - 결과 값을 반환받을 수 있다.
            // Task의 단점
            // - Task 내부에서 MonoBehaviour를 건드리면 안 된다.
            // - 이유: MonoBehaviour는 유니티의 메인 스레드에서 실행되는 이벤트 루프 내에서만
            // -      안전하게 조작되도록 설계되었기 때문
        }
    }

    private long MakeCoffee()
    {
        long sum = 0;

        for (long i = 0; i < 2000000000; i++)
        {
            sum += i;
        }

        Debug.Log("2. 커피가 완성됐습니다!");
        return sum;
    }

    private System.Collections.IEnumerator MakeCoffee_Coroutine()
    {
        long sum = 0;

        for (long i = 0; i < 100; i++)
        {
            sum += i;
        }

        yield return new WaitForSeconds(2f);

        Debug.Log("2. 커피가 완성됐습니다!");
    }
}