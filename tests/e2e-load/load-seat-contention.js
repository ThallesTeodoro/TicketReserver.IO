import { check, fail } from 'k6';
import { Counter } from 'k6/metrics';
import { createEvent, generateUuid, getVenues, holdSeat, openEventSales } from './lib/client.js';
import { CONTENTION_VUS } from './lib/config.js';

const holdsSucceeded = new Counter('holds_succeeded');
const holdsConflicted = new Counter('holds_conflicted');
const holdsUnexpected = new Counter('holds_unexpected');

export const options = {
  scenarios: {
    thundering_herd: {
      executor: 'per-vu-iterations',
      vus: CONTENTION_VUS,
      iterations: 1,
      maxDuration: '1m',
    },
  },
  thresholds: {
    holds_succeeded: ['count==1'],
    holds_conflicted: [`count==${CONTENTION_VUS - 1}`],
    holds_unexpected: ['count==0'],
  },
};

export function setup() {
  const venuesRes = getVenues();
  if (
    venuesRes.res.status !== 200 ||
    !venuesRes.envelope ||
    !Array.isArray(venuesRes.envelope.data) ||
    venuesRes.envelope.data.length === 0
  ) {
    fail(`Setup failed: unable to fetch seeded venues (status=${venuesRes.res.status}).`);
  }

  const venue = venuesRes.envelope.data[0];
  const now = Date.now();
  const suffix = `${now}-${Math.floor(Math.random() * 10000)}`;
  const salesStart = new Date(now - 60_000).toISOString();
  const salesEnd = new Date(now + 86_400_000).toISOString();
  const eventStart = new Date(now + 172_800_000).toISOString();
  const eventEnd = new Date(now + 180_000_000).toISOString();
  const sectionId = venue.sections && venue.sections.length > 0 ? venue.sections[0].id : generateUuid();

  const created = createEvent({
    venueId: venue.id,
    title: `K6 Thundering Herd ${suffix}`,
    slug: `k6-thundering-herd-${suffix}`,
    description: 'Single-seat concurrency contention test',
    category: 'CONCERT',
    salesStartAt: salesStart,
    salesEndAt: salesEnd,
    eventStartAt: eventStart,
    eventEndAt: eventEnd,
    ageRestriction: 18,
    maxTicketsPerUser: 4,
    ticketTiers: [
      {
        sectionId,
        name: 'Contention Tier',
        tierType: 'NUMBERED',
        price: 150.0,
        currency: 'BRL',
        totalQuantity: 100,
        salesStartAt: salesStart,
        salesEndAt: salesEnd,
      },
    ],
  });

  if (created.res.status !== 201 || !created.envelope || !created.envelope.data) {
    fail(`Setup failed: unable to create event (status=${created.res.status}, body=${created.res.body}).`);
  }

  const event = created.envelope.data;
  openEventSales(event.id);

  return {
    eventId: event.id,
    ticketTierId: event.ticketTiers[0].id,
    targetSeatId: generateUuid(),
  };
}

export default function (data) {
  const resObj = holdSeat(
    {
      customerId: generateUuid(),
      eventId: data.eventId,
      currency: 'BRL',
      items: [
        {
          ticketTierId: data.ticketTierId,
          seatId: data.targetSeatId,
          seatLabel: 'TH-01',
          quantity: 1,
          unitPrice: 150.0,
        },
      ],
    },
    true
  );

  if (resObj.res.status === 201) {
    holdsSucceeded.add(1);
  } else if (resObj.res.status === 409) {
    holdsConflicted.add(1);
  } else {
    holdsUnexpected.add(1);
  }

  check(resObj.res, {
    'hold returned expected 201 or 409': (r) => r.status === 201 || r.status === 409,
  });
}
