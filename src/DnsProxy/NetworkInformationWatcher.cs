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

using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;

namespace DnsProxy;

internal sealed class NetworkInformationWatcher
{
	public const string	wmiNetNatNamespace		= @"\\.\root\StandardCimv2";
	public const string wmiNetNatClassPath      = @"\\.\root\StandardCimv2:MSFT_NetNat";
	public const string	wmiNetNatEventQuery		= @"SELECT * FROM __InstanceOperationEvent WITHIN 15 WHERE TargetInstance ISA 'MSFT_NetNat'";

	private static readonly bool				_isNetNatSupported;

	private List<IPAddress>						_dnsAddresses = new();
	private List<NetAddress>					_netAddresses = new();
	private List<NetNat>						_netNats = new();

	private bool								_watching = false;

	private readonly ILogger?					_logger;
	private readonly ManagementEventWatcher?	_netnatEventWatcher;

	public static bool IsNetNatSupported =>		_isNetNatSupported;

	static NetworkInformationWatcher()
	{
		try {
			using var netNatClass = new ManagementClass(wmiNetNatClassPath);
			netNatClass.Get();

			_isNetNatSupported = true;
		}
		catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.NotFound) {
			_isNetNatSupported = false;
		}
	}

	public NetworkInformationWatcher(ILogger? logger)
	{
		_logger = logger;

		if (_isNetNatSupported) {
			_netnatEventWatcher = new(wmiNetNatNamespace, wmiNetNatEventQuery);
			_netnatEventWatcher.EventArrived += NetnatEventWatcher_EventArrived;
		}
	}

	public void Start()
	{
		if (!_watching) {
			 _watching = true;

			UpdateInterfaceInformation(true);
			UpdateNetNatInformation(true);

			NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
			_netnatEventWatcher?.Start();
		}
	}

	public void Stop()
	{
		if (_watching) {
			_watching = false;

			NetworkChange.NetworkAddressChanged -= NetworkChange_NetworkAddressChanged;
			_netnatEventWatcher?.Stop();
		}
	}

	private void UpdateInterfaceInformation(bool forceNotify = false)
	{
		List<NetAddress>	newNetAddresses     = new();
		bool				netAddressesChanged = false;

		List<IPAddress>		newDnsAddresses     = new();
		bool				dnsAddressesChanged = false;

		foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces()) {
			if (nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback) {
				var ipProperties = nic.GetIPProperties();

				foreach (var address in ipProperties.UnicastAddresses) {
					if (address.Address.IsOK()) {
						newNetAddresses.Add(new NetAddress(address.Address, nic.Name));
					}
				}

				foreach (var address in ipProperties.DnsAddresses) {
					if (!newDnsAddresses.Contains(address) && !address.IsIPv6SiteLocal) {
						newDnsAddresses.Add(address);
					}
				}
			}
		}

		newDnsAddresses = newDnsAddresses.OrderBy( a => a.ToString() ).ToList();
		newNetAddresses = newNetAddresses.OrderBy( a => a.ToString() ).ToList();

		if (!Enumerable.SequenceEqual(_netAddresses, newNetAddresses)) {
			_netAddresses       = newNetAddresses;
			netAddressesChanged = true;

			_logger?.LogDebug(EventID.netinfoNetAddressesChanged, "Network addresses changed: {Addresses}",	string.Join(", ", _netAddresses));
		}

		if (!Enumerable.SequenceEqual(_dnsAddresses, newDnsAddresses)) {
			_dnsAddresses       = newDnsAddresses;
			dnsAddressesChanged = true;

			_logger?.LogDebug(EventID.netinfoDnsAddressesChanged, "DNS server addresses changed: {Addresses}", string.Join(", ", _dnsAddresses));
		}

		if (netAddressesChanged || dnsAddressesChanged || forceNotify) {
			NetworkInformationChanged?.Invoke(this, new NetworkInformationChangedEventArgs(_netAddresses.ToList(), _dnsAddresses.ToList(), null));
		}
	}

	private void UpdateNetNatInformation(bool forceNotify = false)
	{
		bool netNatsChanged = false;

		if (_isNetNatSupported) {
			List<NetNat> newNetNats = new();

			using var netNatClass = new ManagementClass(wmiNetNatClassPath);
			foreach (var netNatObject in netNatClass.GetInstances()) {
				try {
					if ((byte)netNatObject["Active"] == 1) {
						newNetNats.Add(new NetNat((string)netNatObject["InternalIPInterfaceAddressPrefix"]));
					}
				}
				catch (Exception ex) {
					_logger?.LogError(EventID.netinfoInvalidWmiInstance, ex, "Invalid MSFT_NetNat instance");
				}
			}

			newNetNats = newNetNats.OrderBy( n => n.ToString() ).ToList();

			if (!Enumerable.SequenceEqual(_netNats, newNetNats)) {
				_netNats       = newNetNats;
				netNatsChanged = true;

				_logger?.LogDebug(EventID.netinfoNetNatsChanged, "NetNats changed: {Nats}", string.Join(", ", _netNats));
			}
		}

		if (netNatsChanged || forceNotify) {
			NetworkInformationChanged?.Invoke(this, new NetworkInformationChangedEventArgs(null, null, _netNats.ToList()));
		}
	}

	// Events

	public event EventHandler<NetworkInformationChangedEventArgs>?	NetworkInformationChanged;

	private void NetworkChange_NetworkAddressChanged(object? sender, EventArgs evt)
	{
		UpdateInterfaceInformation();
	}

	private void NetnatEventWatcher_EventArrived(object sender, EventArrivedEventArgs evt)
	{
		UpdateNetNatInformation();
	}
}
