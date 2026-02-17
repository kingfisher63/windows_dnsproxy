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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace DnsProxy;

internal sealed class ProxyService : BackgroundService
{
	public const string displayName = "DNS Proxy Service";

	private readonly	object							_lock = new();
	private readonly	ILogger							_logger;
	private readonly	ILogger?						_debugLogger;
	private				CancellationToken				_stoppingToken;

	private				bool							_listenAuto;
	private readonly	List<IPAddress>					_listenAddresses = new();
	private				List<IPAddress>					_dnsAddresses = new();
	private				List<NetAddress>				_netAddresses = new();
	private				List<NetNat>					_netNats = new();
	private readonly	Dictionary<string,ProxyServer>	_proxyServers = new();

	private readonly	NetworkInformationWatcher		_networkInformationWatcher;
	private readonly	DnsProxyOptions					_options;

	public ProxyService(IOptions<DnsProxyOptions> options, ILogger<ProxyService> logger)
	{
		_logger  = logger;
		_options = options.Value;

		if (logger.IsEnabled(LogLevel.Debug)) {
			_debugLogger = logger;
		}

		_networkInformationWatcher = new(_debugLogger);
		_networkInformationWatcher.NetworkInformationChanged += NetworkInformation_NetworkInformationChanged;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		_stoppingToken = stoppingToken;

		try {
			await Task.Yield();

			InitListenAddresses();

			List<string> listenAddresses = new();
			if (_listenAuto) {
				listenAddresses.Add("Auto");
			}
			listenAddresses.AddRange(_listenAddresses.Select( a => a.ToString() ));

			_logger.LogInformation(EventID.serviceStarted, "{Service} has started\nListen addresses: {Addresses}",	displayName, string.Join(", ", listenAddresses));

			_networkInformationWatcher.Start();
			await Task.Delay(Timeout.Infinite, _stoppingToken);
		}
		catch (OperationCanceledException)
		{
			_networkInformationWatcher.Stop();

			lock(_lock) {
				_dnsAddresses.Clear();
				_netAddresses.Clear();
				_netNats.Clear();

				UpdateProxyServers();
			}

			_logger.LogInformation(EventID.serviceStopped, "{Service} has stopped normally", displayName);
		}
		catch (Exception ex) {
			_logger.LogError(EventID.serviceStopped, ex, "{Service} has stopped abnormally", displayName);

			Environment.Exit(1);
		}
	}

	private void InitListenAddresses()
	{
		foreach (var listenAddress in _options.Listen) {
			if (listenAddress.ToLower() == "auto") {
				_listenAuto = NetworkInformationWatcher.IsNetNatSupported;
				if (!_listenAuto) {
					_logger.LogWarning(EventID.listenAddressAutoDisabled, "Hyper-V is not installed. Automatic listen addresses are disabled.");
				}
			} else {
				try {
					var ipAddress = IPAddress.Parse(listenAddress);

					if (ipAddress.IsOK()) {
						if (!_listenAddresses.Contains(ipAddress)) {
							 _listenAddresses.Add(ipAddress);
						}
					} else {
						_logger.LogWarning(EventID.listenAddressDiscarded, "Listen address discarded: {Address}", listenAddress);
					}
				}
				catch (FormatException) {
					_logger.LogError(EventID.listenAddressInvalid, "Invalid listen address: {Address}", listenAddress);
				}
			}
		}
	}

	private void StartProxyServer(IPAddress ipAddress, string interfaceName)
	{
		if (!_proxyServers.ContainsKey(ipAddress.ToString())) {
			_debugLogger?.LogDebug(EventID.proxyServerStarting, "Starting DNS proxy server on {Adddress} ({Interface})", ipAddress, interfaceName);

			var proxyServer = new ProxyServer(ipAddress, _options.QueryTimeout, _dnsAddresses, _debugLogger, _stoppingToken);
			_proxyServers.Add(ipAddress.ToString(), proxyServer);

			_ = Task.Run(async () =>
			{
				try {
					await proxyServer.StartAsync(_options.ServerStartMaxTries, _options.ServerStartRetryDelay, _stoppingToken);

					_logger.LogInformation(EventID.proxyServerStarted, "DNS proxy server started on {Address} ({Interface})", ipAddress, interfaceName);
				}
				catch (OperationCanceledException) {
				}
				catch (Exception ex) {
					_logger.LogError(EventID.proxyServerStartFailed, ex, "DNS proxy server failed to start on {Address} ({Interface})", ipAddress, interfaceName);
				}
			});
		}
	}

	private void StopProxyServer(IPAddress ipAddress)
	{
		if (_proxyServers.TryGetValue(ipAddress.ToString(), out ProxyServer? proxyServer)) {
			proxyServer.Stop();
			_proxyServers.Remove(ipAddress.ToString());

			_logger.LogInformation(EventID.proxyServerStopped, "DNS proxy server stopped on {Address}", ipAddress);
		}
	}

	private void UpdateProxyServers()
	{
		var bindAddresses  = new List<NetAddress>();
		var boundAddresses = _proxyServers.Values.Select( server => server.IPAddress ).ToList();

		// Determine IP addresses for binding a DNS proxy server

		foreach (var netAddress in _netAddresses) {
			if (_listenAddresses.Contains(netAddress.Address)) {
				bindAddresses.Add(netAddress);
			} else
			if (_listenAuto && netAddress.Address.AddressFamily == AddressFamily.InterNetwork) {
				if (_netNats.FindIndex( netnat => netnat.NetworkAddress.Equals(netAddress.Address.GetNetworkAddress(netnat.PrefixLength)) ) >= 0) {
					bindAddresses.Add(netAddress);
				}
			}
		}

		_debugLogger?.LogDebug(
			EventID.proxyServersUpdating,
			"Updating proxy servers\nAuto listen: {AU}\nListen addresses: {LA}\nNetwork addresses: {NA}\nNetNats: {NN}\nBind addresses: {BIA}\nBound addresses: {BOA}",
			_listenAuto,
			string.Join(", ", _listenAddresses),
			string.Join(", ", _netAddresses),
			string.Join(", ", _netNats),
			string.Join(", ",  bindAddresses),
			string.Join(", ",  boundAddresses)
		);

		// Start DNS proxy servers on new bind IP addresses

		foreach (var bindAddress in bindAddresses) {
			if (boundAddresses.FindIndex( boundAddress => boundAddress.Equals(bindAddress.Address) ) < 0) {
				StartProxyServer(bindAddress.Address, bindAddress.InterfaceName);
			}
		}

		// Stop DNS proxy servers on obsolete bound IP addresses

		foreach (var boundAddress in boundAddresses) {
			if (bindAddresses.FindIndex( bindAddress => bindAddress.Address.Equals(boundAddress) ) < 0) {
				StopProxyServer(boundAddress);
			}
		}
	}

	// Events

	private void NetworkInformation_NetworkInformationChanged(object? sender, NetworkInformationChangedEventArgs evt)
	{
		lock(_lock) {
			if (evt.NewDnsAddresses != null) {
				foreach (var proxyServer in _proxyServers.Values) {
					proxyServer.SetRemoteDNSServerAddresses(evt.NewDnsAddresses);
				}
			}

			_dnsAddresses = evt.NewDnsAddresses ?? _dnsAddresses;
			_netAddresses = evt.NewNetAddresses ?? _netAddresses;
			_netNats      = evt.NewNetNats      ?? _netNats;

			UpdateProxyServers();
		}
	}
}
