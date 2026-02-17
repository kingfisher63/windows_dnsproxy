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

using System;
using System.Net;

namespace DnsProxy;

internal sealed class NetNat
{
	public  IPAddress	 NetworkAddress { get; private set; }
	public  string		 Prefix			{ get; private set; }
	public  int			 PrefixLength	{ get; private set; }

	public NetNat(string prefix)
	{
		Prefix = prefix;

		var prefixParts = prefix.Split('/');
		if (prefixParts.Length != 2) {
			throw new ArgumentException(string.Format($"'{prefix}' is not a valid IPv4 prefix"));
		}

		NetworkAddress = IPAddress.Parse(prefixParts[0]);
		PrefixLength   = Convert.ToInt32(prefixParts[1]);
	}

	public override bool	Equals(object? comparand) => comparand is NetNat netNat && netNat.Prefix == Prefix;
	public override int		GetHashCode() => NetworkAddress.GetHashCode();
	public override string	ToString()    => Prefix;
}
