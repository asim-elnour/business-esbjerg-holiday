namespace Service;

// ma bniqra el saa direkt, ashan el tests tiqdar tuqqef el waqt ala yom wahad
public interface IDateTimeProvider
{
    DateTime Now { get; }
}

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime Now => DateTime.Now;
}
