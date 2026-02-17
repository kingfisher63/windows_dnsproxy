/*
   Copyright [yyyy] [name of copyright owner]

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

using System;

namespace DnsProxy;

public class DnsProxyOptions
{
	public const string section = "DnsProxy";

	public const int	queryTimeoutMin					= 1000;
	public const int	queryTimeoutMax					= 10000;
	public const int	queryTimeoutDefault				= 5000;

	public const int	serverStartMaxTriesMin			= 1;
	public const int	serverStartMaxTriesMax			= 10;
	public const int	serverStartMaxTriesDefault		= 5;

	public const int	serverStartRetryDelayMin		= 1000;
	public const int	serverStartRetryDelayMax		= 10000;
	public const int	serverStartRetryDelayDefault	= 2000;

	// DnsProxy:Listen

	public string[] Listen	{ get; set; } = Array.Empty<string>();

	// DnsProxy:QueryTimeout

	private int _queryTimeout = queryTimeoutDefault;
	public int   QueryTimeout
	{
		get => _queryTimeout;
		set => _queryTimeout = Math.Max(queryTimeoutMin, Math.Min(value, queryTimeoutMax));
	}
	// DnsProxy:ServerStartMaxRetries

	private int _serverStartMaxTries = serverStartMaxTriesDefault;
	public int   ServerStartMaxTries
	{
		get => _serverStartMaxTries;
		set => _serverStartMaxTries = Math.Max(serverStartMaxTriesMin, Math.Min(value, serverStartMaxTriesMax));
	}

	// DnsProxy:ServerStartRetryDelay

	private int _serverStartRetryDelay = serverStartRetryDelayDefault;
	public int   ServerStartRetryDelay
	{
		get => _serverStartRetryDelay;
		set => _serverStartRetryDelay = Math.Max(serverStartRetryDelayMin, Math.Min(value, serverStartRetryDelayMax));
	}
}
