# LTSP_Management — 개발 로그

---

## 2026-04-29 — FTP 부하 시 Thread Count 급증 원인 분석

### 현상

FTP 관련 부하(파일 retrieve)가 심해지면 프로세스 Thread 수가 급격히 증가한다.
항상 발생하지 않고 여러 location에서 동시 retrieve가 트리거될 때 두드러진다.

### 분석된 원인

#### [HIGH] `CopyToAsync`에 타임아웃 없음 — `RetrieveClass.cs:197`

```csharp
request.Timeout = timeoutMs;          // FTP 컨트롤 연결 단계만 적용
request.ReadWriteTimeout = timeoutMs; // 소켓 수준 설정

await responseStream.CopyToAsync(fileStream);  // ← 타임아웃 없음
```

- `request.Timeout` / `ReadWriteTimeout`은 초기 FTP 연결 협상 단계에만 적용된다.
- 데이터 전송 단계(`CopyToAsync`)에는 별도 타임아웃이 적용되지 않는다.
- FTP 서버가 전송 도중 응답을 멈추면 OS TCP 타임아웃(수 분)까지 Task가 블록된다.
- .NET Framework 4.8에서 `FtpWebResponse.GetResponseStream()`은 내부적으로
  비동기 I/O 지원이 불완전해 `CopyToAsync`가 ThreadPool 스레드를 점유하기도 한다.
- 이 상태에서 해당 location의 `SemaphoreSlim`은 계속 잠긴 채 유지된다.

#### [HIGH] 최대 7개 location 동시 FTP 다운로드 — `RetrieveClass.cs`

- 7개 location(FLZ, FRZ, CLZ, CRZ, ZB1_CPS, ZB2_CPS, ZB3_CPS)은 각각 독립적인
  `SemaphoreSlim`을 가지므로 **모두 동시에 실행**될 수 있다.
- ZedX 계열 4개는 파일을 `.svo2` + `.tar.gz` **2개씩 순차** 다운로드한다(`BuildNormalFiles`).
- `.svo2`는 비디오 파일로 크기가 수백 MB~수 GB에 달할 수 있다.
- 결과: 7개 장기 Task + 250ms `Event_Timer` ThreadPool 점유 → ThreadPool 포화
  → .NET이 500ms마다 스레드를 주입 → Thread 수 증가.

#### [MEDIUM] `Task.Run` fire-and-forget — `RetrieveClass.cs:27`

```csharp
public static void TryStartRetrieve(string location)
{
    Task.Run(() => RetrieveAsync(location));  // 반환된 Task 미관찰
}
```

- Rising edge가 발생할 때마다 **무조건 새 ThreadPool Task를 생성**한다.
- `SemaphoreSlim`이 중복 실행을 막지만, 세마포어 진입 실패 시에도 Task 생성→즉시 종료
  과정이 발생해 풀 압력이 누적된다.
- 소켓 불안정 등으로 `SocketVar.Reset()` → 재연결이 반복되면 rising edge도 반복된다.

#### [LOW] `AsyncSocket.ConnectCallback` — Timer를 `try` 바깥에서 무조건 생성 — `AsyncSocekt_ILK_2.cs:1134`

```csharp
private void ConnectCallback(IAsyncResult ar)
{
    _timer = new Timer(...);  // EndConnect 성공 여부와 무관하게 생성
    _onConnecting = false;
    try { _socket.EndConnect(ar); ... }
    catch { ... }
}
```

- `EndConnect`가 실패해도 Timer가 생성되어 1초마다 ThreadPool 콜백을 발생시킨다.
- `Reset()`이 `_timer.Dispose()` 후 `_timer = null`을 하지 않아, stale `ConnectCallback`이
  뒤늦게 도착하면 새 Timer가 orphan 상태로 생성될 수 있다(`AsyncSocekt_ILK_2.cs:913`).

### 미수정 상태 (분석만 완료)

위 항목들은 현재 코드에 그대로 존재하며, 수정은 미적용이다.
수정 시 우선순위: [HIGH] `CopyToAsync` 타임아웃 추가 → [HIGH] 동시 download 수 제한 → [MEDIUM] rising edge 중복 방지 강화.
