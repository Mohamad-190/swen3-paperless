using DocVault.BatchService;
using DocVault.Core.BusinessEntities;
using DocVault.Core.Infrastructure;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Validation;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quartz;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<DocVaultDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DocVaultDb")));
builder.Services.AddScoped<IAccessStatisticRepository, AccessStatisticRepository>();
builder.Services.AddSingleton<IValidator<AccessStatistic>, AccessStatisticValidator>();
builder.Services.AddSingleton<IAccessLogParser, AccessLogParser>();

// Zeitplan, Ordner und Dateinamensmuster kommen aus der Konfiguration (Abschnitt "Batch" / Batch__* Env-Variablen)
builder.Services.Configure<BatchOptions>(builder.Configuration.GetSection(BatchOptions.SectionName));
var cron = (builder.Configuration.GetSection(BatchOptions.SectionName).Get<BatchOptions>() ?? new BatchOptions()).Cron;

builder.Services.AddQuartz(quartz => quartz.ScheduleJob<AccessLogImportJob>(trigger => trigger.WithCronSchedule(cron)));
builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

builder.Build().Run();
