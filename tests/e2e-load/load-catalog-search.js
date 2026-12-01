import { check, sleep } from 'k6';
import { getVenues, listEvents, searchEvents } from './lib/client.js';
import { DEFAULT_READ_THRESHOLDS, READ_DURATION, READ_VUS } from './lib/config.js';

export const options = {
  scenarios: {
    read_stress: {
      executor: 'ramping-vus',
      startVUs: 1,
      stages: [
        { duration: '5s', target: READ_VUS },
        { duration: READ_DURATION, target: READ_VUS },
        { duration: '5s', target: 0 },
      ],
      gracefulRampDown: '5s',
    },
  },
  thresholds: DEFAULT_READ_THRESHOLDS,
};

export default function () {
  const venuesRes = getVenues();
  check(venuesRes.res, {
    'GET /venues status is 200': (r) => r.status === 200,
  });

  const eventsRes = listEvents('page=1&pageSize=10');
  check(eventsRes.res, {
    'GET /events status is 200': (r) => r.status === 200,
  });

  const searchRes = searchEvents('Festival');
  check(searchRes.res, {
    'GET /search status is 200': (r) => r.status === 200,
  });

  sleep(0.2);
}
