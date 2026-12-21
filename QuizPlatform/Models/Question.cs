namespace QuizPlatform.Models
{
    public class Question
    {
        public int Id { get; set; }
        public int TestId { get; set; }
        public string Text { get; set; } = "";
        public string Type { get; set; } = "single";
        public int Points { get; set; } = 1;
    }
}