using System;


using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Microsoft.Azure.Functions.Worker;



namespace CallSproc
{
    public class TimeTrigger
    {
        private readonly ILogger _logger;

        public TimeTrigger(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<TimeTrigger>();
        }

        [Function(nameof(TimeTrigger))]
        [FixedDelayRetry(5, "00:00:10")]
        public async Task RunAsync([TimerTrigger("0 */30 * * * *")] string timerInfo, FunctionContext context)
        {
            _logger.LogInformation("Function executed at: {ExecutionTime}", DateTime.UtcNow);

            string connString = Environment.GetEnvironmentVariable("SqlConnectionString") ?? "";
            for (int attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        await conn.OpenAsync(); // Fixed the issue by using OpenAsync instead of Open
                        SqlCommand cmd = new SqlCommand("EXEC dbo.spGettop100", conn);
                        await cmd.ExecuteNonQueryAsync(); // Use ExecuteNonQueryAsync for async execution
                        _logger.LogInformation("Stored procedure executed successfully.");
                        await conn.CloseAsync();
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation("Error executing attempt {AttemptNumber}: {ErrorMessage}", attempt + 1, ex.Message);
                    await Task.Delay(30000);
                }
            }
        }
    }
}
