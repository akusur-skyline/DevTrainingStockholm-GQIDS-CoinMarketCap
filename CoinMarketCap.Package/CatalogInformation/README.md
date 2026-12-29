# CoinMarketCap

## About

Installs two GQI ad hoc data sources for the cached data collected by the
Exercise HTTP CoinMarketCap training connector.

## Key Features

- Query cached cryptocurrency categories.
- Query cached latest cryptocurrency listings.
- Combine matching elements or select one by its agent/element ID.
- Keep rows identifiable across elements with stable, element-qualified keys.

## Use Cases

Use the sources in dashboards or low-code apps to compare cryptocurrency listings
and categories already available in DataMiner.

## Prerequisites

- DataMiner 10.6.6 or later, with GQI available.
- An accessible element using Exercise HTTP CoinMarketCap version 1.0.0.1
  (or Production pointing to that version).
- Populated cached listings table 1000 and categories table 1100.

## Technical Reference

The package installs **CoinMarketCap - Cached categories** and
**CoinMarketCap - Cached latest listings**. It does not install the connector,
create elements, call the public CoinMarketCap API, or require an API key.