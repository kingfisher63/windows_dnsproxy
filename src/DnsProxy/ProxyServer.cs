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

using ARSoft.Tools.Net.Dns;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace DnsProxy;

internal sealed class ProxyServer
{
	const int transportTimeout	= 5000; // Milliseconds

	private readonly	object				_lock = new();
	private readonly	ILogger?			_logger;
	private readonly	CancellationToken	_token;

	private				DnsClient?			_dnsClient;
	private				DnsServer?			_dnsServer;
	private readonly	IPAddress			_ipAddress;
	private readonly	int					_queryTimeout;

	public IPAddress IPAddress => _ipAddress;

	public ProxyServer(IPAddress ipAddress, int queryTimeout, List<IPAddress> dnsAddresses, ILogger? logger, CancellationToken token)
	{
		_ipAddress    = ipAddress;
		_queryTimeout = queryTimeout;
		_logger       = logger;
		_token        = token;

		_dnsClient = dnsAddresses.Count == 0 ? null : new DnsClient(dnsAddresses, _queryTimeout) { IsResponseValidationEnabled = true };
	}

	public void SetRemoteDNSServerAddresses(List<IPAddress> dnsAddresses)
	{
		lock (_lock) {
			_dnsClient = dnsAddresses.Count == 0 ? null : new DnsClient(dnsAddresses, _queryTimeout) { IsResponseValidationEnabled = true };
		}
	}

	public async Task StartAsync(int maxTries, int retryDelay, CancellationToken token)
	{
		if (_dnsServer == null) {
			for (int i=1;; i++) {
				token.ThrowIfCancellationRequested();

				try {
					var dnsServer = new DnsServer(new TcpServerTransport(_ipAddress, transportTimeout), new UdpServerTransport(_ipAddress, transportTimeout));
					dnsServer.QueryReceived += DnsServer_QueryReceived;
					dnsServer.Start();

					_dnsServer = dnsServer;
					return;
				}
				catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressNotAvailable && i < maxTries) {
					_logger?.LogDebug(
						EventID.proxyServerStartDelayed,
						"IP address {Address} is not (yet) valid. Retrying DNS server start in {Delay} ms.",
						_ipAddress, retryDelay
					);
				}

				await Task.Delay(retryDelay, token);
			}
		}
	}

	public void Stop()
	{
		_dnsServer?.Stop();
		_dnsServer = null;
	}

	// Events

	private async Task DnsServer_QueryReceived(object sender, QueryReceivedEventArgs evt)
	{
		if (evt.Query is DnsMessage query) {
			_logger?.LogDebug(
				EventID.dnsQuery,
				"DNS query: {Question}\n\n{Info}\nTransaction ID: {ID}",
				query.GetQuestion(), query.GetInfo(), query.TransactionID
			);

			try {
				DnsClient?	client;
				DnsMessage?	response;

				lock(_lock) {
					client = _dnsClient;
				}

				if (client != null) {
					response = await client.SendMessageAsync(query, _token);
				} else {
					response = query.CreateResponseInstance();
					response.ReturnCode = ReturnCode.ServerFailure;
				}

				if (response != null) {
					evt.Response = response;

					_logger?.LogDebug(
						EventID.dnsResponse,
						"DNS response: {Question}\n\n{Info}\nTransaction ID: {ID}\nReturn code: {ReturnCode}\n",
						response.GetQuestion(), response.GetInfo(), response.TransactionID, response.ReturnCode
					);
				}
			}
			catch (Exception ex) {
				_logger?.LogError(EventID.dnsQueryFailed, ex, "DNS query failed: {Question}", query.GetQuestion());
			}
		}
	}
}
