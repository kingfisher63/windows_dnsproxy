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

using System.Collections.Generic;
using System.Net;

namespace DnsProxy;

internal sealed class NetworkInformationChangedEventArgs
{
	public readonly List<NetAddress>?	NewNetAddresses;
	public readonly List<IPAddress>?	NewDnsAddresses;
	public readonly List<NetNat>?		NewNetNats;

	public NetworkInformationChangedEventArgs(List<NetAddress>? newNetAddresses, List<IPAddress>? newDnsAddresses, List<NetNat>? newNetNats)
	{
		NewNetAddresses = newNetAddresses;
		NewDnsAddresses = newDnsAddresses;
		NewNetNats      = newNetNats;
	}
}
