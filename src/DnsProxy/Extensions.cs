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

using ARSoft.Tools.Net;
using ARSoft.Tools.Net.Dns;
using System.Collections.Generic;
using System.Net;

namespace DnsProxy;

internal static class Extensions
{
	public static string GetInfo(this DnsMessage message)
	{
		List<string> flags = new();

		if (message.IsAuthoritiveAnswer) { flags.Add("AA"); }
		if (message.IsAuthenticData)     { flags.Add("AD"); }
		if (message.IsCheckingDisabled)  { flags.Add("CD"); }
		if (message.IsDnsSecOk)          { flags.Add("DO"); }
		if (message.IsQuery)             { flags.Add("QR"); }
		if (message.IsRecursionAllowed)  { flags.Add("RA"); }
		if (message.IsRecursionDesired)  { flags.Add("RD"); }
		if (message.IsTruncated)         { flags.Add("TC"); }

		return $"EDNS: {message.IsEDnsEnabled.ToString().ToLower()}\n" +
			   $"Flags: {string.Join(" ", flags)}\n" +
			   $"Records: questions={message.Questions.Count}" +
			           $" answers={message.AnswerRecords.Count}" +
					   $" additional={message.AdditionalRecords.Count}" +
					   $" authority={message.AuthorityRecords.Count}";
	}

	public static string GetQuestion(this DnsMessage message)
	{
		return message.Questions.Count > 0 ? $"{message.Questions[0].Name} {message.Questions[0].RecordClass} {message.Questions[0].RecordType}" : "???";
	}

	public static bool IsOK(this IPAddress ipAddress)
	{
		return !( IPAddress.IsLoopback(ipAddress) || ipAddress.IsMulticast() || ipAddress.IsIPv6LinkLocal || ipAddress.IsIPv6SiteLocal );
	}
}
