using System.IO;
using System.Runtime.CompilerServices;

namespace SCAT.API.Services
{
    public class ScatException : System.Exception
    {
        public enum ErrorCode
        {
            None = 0,
            Unknown,
            NotFound,
            MissingParameters,
            BadRequest,
            Unauthorized, // reserved for activity team member access violations
            ServiceUnavailable
        }

        public static void Throw(string message, ErrorCode errorCode,
            [CallerLineNumber] int callerLine = 0,
            [CallerFilePath] string callerPath = null,
            [CallerMemberName] string callerMethod = null)
        {
            throw new ScatException(message, errorCode, callerPath, callerLine, callerMethod);
        }

        ScatException(string message, ErrorCode errorCode, string callerPath, int callerLine, string callerMethod)
        {
            ScatMessage = message;
            ScatErrorCode = errorCode;
            CallerFile = Path.GetFileName(callerPath);
            CallerLine = callerLine;
            CallerMethod = callerMethod;
        }

        public string ScatMessage { get; }
        public ErrorCode ScatErrorCode { get; }
        public string CallerFile { get; }
        public int CallerLine { get; }
        public string CallerMethod { get; }
    }
}
