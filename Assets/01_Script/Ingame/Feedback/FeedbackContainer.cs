// IFeedback들을 담아두고 한 번에 재생하는 클래스
public class FeedbackContainer
{
    private readonly IFeedback[] _feedbacks;


    public FeedbackContainer(IFeedback[] feedbacks)
    {
        // 전달받은 연출 목록을 보관한다.
        _feedbacks = feedbacks;
    }

    public void PlayAll(ClickInfo clickInfo)
    {
        // 담아둔 연출을 순서대로 재생한다.
        foreach (IFeedback feedback in _feedbacks)
        {
            feedback.Play(clickInfo);
        }
    }
}