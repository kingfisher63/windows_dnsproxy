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

namespace DnsProxy;

internal static class EventID
{
	public const int	serviceStarted					= 1000;
	public const int	serviceStopped					= 1001;

	public const int	listenAddressAutoDisabled		= 1010;
	public const int	listenAddressDiscarded			= 1011;
	public const int	listenAddressInvalid			= 1012;

	public const int	netinfoDnsAddressesChanged		= 1020;
	public const int	netinfoNetAddressesChanged		= 1021;
	public const int	netinfoNetNatsChanged			= 1022;
	public const int	netinfoInvalidWmiInstance		= 1023;

	public const int	proxyServersUpdating			= 1030;
	public const int	proxyServerStarting				= 1031;
	public const int	proxyServerStarted				= 1032;
	public const int	proxyServerStartDelayed			= 1033;
	public const int	proxyServerStartFailed			= 1034;
	public const int	proxyServerStopped				= 1035;
	public const int	proxyServerUpdateDnsAddresses	= 1036;

	public const int	dnsQuery						= 1040;
	public const int	dnsQueryFailed					= 1041;
	public const int	dnsResponse						= 1042;
}
