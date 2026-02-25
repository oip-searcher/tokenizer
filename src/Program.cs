using Tokenizer.Options;
using Tokenizer.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<TokenizerOptions>(
    builder.Configuration.GetSection(TokenizerOptions.SectionName));

builder.Services.AddHostedService<TokenizerWorker>();

var app = builder.Build();

app.Run();