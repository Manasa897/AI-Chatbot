using Microsoft.AspNetCore.Mvc;

namespace AI_Chatbot.Controllers
{
    [ApiController]
    [Route("chat")]
    public class ChatController : ControllerBase
    {
        private static readonly ILlmClient Client = BuildClient();

        private static ILlmClient BuildClient()
        {
            var provider = Environment.GetEnvironmentVariable("LLM_PROVIDER")?.ToLowerInvariant() ?? "openai";

            return provider switch
            {
                "ollama" => new OllamaClient(
                    model: Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "llama3"
                ),
                _ => new OpenAiClient(
                    apiKey: Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                             ?? throw new InvalidOperationException("Set OPENAI_API_KEY in Debug environment variables."),
                    model: Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini",
                    endpoint: Environment.GetEnvironmentVariable("OPENAI_ENDPOINT") // for Azure OpenAI; leave empty for OpenAI
                )
            };
        }

        public record ChatRequest(string message);
        public record ChatResponse(string reply);

        [HttpPost]
        public async Task<ActionResult<ChatResponse>> Post([FromBody] ChatRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.message))
                return BadRequest("message is required.");

            var reply = await Client.AskAsync(req.message);
            return Ok(new ChatResponse(reply));
        }
    }
}
