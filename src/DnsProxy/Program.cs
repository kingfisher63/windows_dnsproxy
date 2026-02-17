/*
   Copyright 2023 Roger Hünen

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
 */

using DnsProxy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Configuration;
using Microsoft.Extensions.Logging.EventLog;

var hostBuilder = Host.CreateApplicationBuilder(args);
hostBuilder.Services.AddHostedService<ProxyService>();
hostBuilder.Services.AddWindowsService(options => options.ServiceName = ProxyService.displayName);
hostBuilder.Services.Configure<DnsProxyOptions>(hostBuilder.Configuration.GetSection(DnsProxyOptions.section));

LoggerProviderOptions.RegisterProviderOptions<EventLogSettings, EventLogLoggerProvider>(hostBuilder.Services);

hostBuilder.Build().Run();
