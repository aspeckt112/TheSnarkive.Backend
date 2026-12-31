# The Snarkive Backend

The local API imports raw episode metadata from one private Patreon RSS feed. It polls on startup and every 15 minutes by default. It stores enclosure URLs, not audio files, and does not track processing progress.

## Run locally

Set the private RSS URL in the Aspire AppHost's .NET user-secrets store, then run with Docker running:

```sh
dotnet user-secrets set 'Parameters:patreon-rss-url' '<private RSS URL>' --project src/TheSnarkive.Backend.AppHost
dotnet run --project src/TheSnarkive.Backend.AppHost --launch-profile https
```

AppHost forwards the secret to the required `PatreonRss:FeedUrl` API setting and runs the database migrations before the API starts. The optional `PatreonRss:PollInterval` setting accepts a time span such as `00:05:00`.

Use the API's loopback address in the Aspire dashboard. For example, with `API_URL` set to that address:

```sh
curl "$API_URL/raw-episodes?limit=50"
curl "$API_URL/raw-episodes?afterId=42&limit=50"
curl "$API_URL/raw-episodes/42"
```

Use the last `nextAfterId` to resume listing; keep the previous cursor when `items` is empty. Fetch an episode by ID for its latest stored enclosure URL, including its signature. Keep the API on localhost: these routes are unauthenticated and return private links. API-key protection is follow-up work before exposing them beyond localhost.

The episode list accepts `afterId` values greater than or equal to zero (default `0`) and `limit` values from 1 through 200 (default `50`). Invalid values return `400` with a validation Problem Details response.