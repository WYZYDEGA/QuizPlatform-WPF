namespace QuizPlatform.Models
{
    public class UserAnswer
    {
        public int Id { get; set; }
        public int AttemptId { get; set; }
        public int QuestionId { get; set; }
        public string Value { get; set; } = "";
        public bool IsCorrect { get; set; }
        public int EarnedPoints { get; set; }
    }
}