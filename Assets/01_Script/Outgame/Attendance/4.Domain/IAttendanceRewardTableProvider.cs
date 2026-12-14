using System.Threading.Tasks;

// 출석 보상 표를 가져오는 공급자 인터페이스. 서버든 에셋이든 가져오는 방법은 구현체만 안다.
public interface IAttendanceRewardTableProvider
{
    // 보상 표를 비동기로 가져온다. 가져오지 못하면 예외를 던진다
    Task<IAttendanceRewardTable> LoadAsync();
}
