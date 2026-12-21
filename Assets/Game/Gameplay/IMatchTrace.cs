public interface IMatchTrace
{
    void Main(string evt, string message);
    void Agent(int seat, string evt, string message);
}
