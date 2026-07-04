[System.Serializable]
public class SessionQuestionnaire
{
    public int age;
    public string gender;
    public string experienceInVR;
    public string experienceInMakingGestures;
    public string sessionId;
    public string timestamp;
    public string handedness;

    public override string ToString()
    {
        return $"SessionQuestionnaire:\n" +
               $"  SessionId: {sessionId}\n" +
               $"  Timestamp: {timestamp}\n" +
               $"  Age: {age}\n" +
               $"  Gender: {gender}\n" +
               $"  Handedness: {handedness}\n" +
               $"  ExperienceInVR: {experienceInVR}\n" +
               $"  ExperienceInHandGestures: {experienceInMakingGestures}";
    }
}