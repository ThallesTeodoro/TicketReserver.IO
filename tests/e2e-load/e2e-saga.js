import { check, fail, sleep } from 'k6';
import {
  cancelReservation,
  checkoutReservation,
  createEvent,
  generateUuid,
  getReservation,
  getVenues,
  holdSeat,
  openEventSales,
  searchEvents,
} from './lib/client.js';
import {
  CDC_POLL_INTERVAL_S,
  CDC_POLL_MAX_ATTEMPTS,
  SAGA_POLL_INTERVAL_S,
  SAGA_POLL_MAX_ATTEMPTS,
} from './lib/config.js';

export const options = {
  scenarios: {
    e2e_saga: {
      executor: 'shared-iterations',
      vus: 1,
      iterations: 1,
      maxDuration: '2m',
    },
  },
  thresholds: {
    checks: ['rate==1.0'],
  },
};

function buildEventPayload(venue) {
  const now = Date.now();
  const suffix = `${now}-${Math.floor(Math.random() * 10000)}`;
  const salesStart = new Date(now - 60_000).toISOString();
  const salesEnd = new Date(now + 86_400_000).toISOString();
  const eventStart = new Date(now + 172_800_000).toISOString();
  const eventEnd = new Date(now + 180_000_000).toISOString();
  const sectionId = venue.sections && venue.sections.length > 0 ? venue.sections[0].id : generateUuid();

  return {
    venueId: venue.id,
    title: `K6 E2E Rock Festival ${suffix}`,
    slug: `k6-e2e-rock-festival-${suffix}`,
    description: 'Automated E2E Saga validation event',
    category: 'CONCERT',
    salesStartAt: salesStart,
    salesEndAt: salesEnd,
    eventStartAt: eventStart,
    eventEndAt: eventEnd,
    ageRestriction: 18,
    bannerUrl: 'https://example.com/banner.png',
    maxTicketsPerUser: 4,
    ticketTiers: [
      {
        sectionId,
        name: 'VIP Numerada',
        tierType: 'NUMBERED',
        price: 250.0,
        currency: 'BRL',
        totalQuantity: 100,
        salesStartAt: salesStart,
        salesEndAt: salesEnd,
      },
    ],
  };
}

export default function () {
  // 1. Discover seeded venue
  const venuesRes = getVenues();
  const venuesOk = check(venuesRes.res, {
    'GET /venues returned 200': (r) => r.status === 200,
    'at least one venue is seeded': () =>
      venuesRes.envelope && Array.isArray(venuesRes.envelope.data) && venuesRes.envelope.data.length > 0,
  });
  if (!venuesOk) {
    fail('No venues found in catalog_events_db. Ensure database seeds are applied.');
  }

  const venue = venuesRes.envelope.data[0];

  // 2. Create event & open sales
  const eventPayload = buildEventPayload(venue);
  const created = createEvent(eventPayload);
  const createOk = check(created.res, {
    'POST /events returned 201': (r) => r.status === 201,
    'created event has id and ticketTiers': () =>
      created.envelope &&
      created.envelope.data &&
      created.envelope.data.id &&
      Array.isArray(created.envelope.data.ticketTiers) &&
      created.envelope.data.ticketTiers.length > 0,
  });
  if (!createOk) {
    fail(`Failed to create event: status=${created.res.status} body=${created.res.body}`);
  }

  const event = created.envelope.data;
  const tierId = event.ticketTiers[0].id;
  openEventSales(event.id);

  // 3. Poll ElasticSearch until Debezium CDC + TR.HW.Repl indexes the event
  let replicated = false;
  for (let attempt = 1; attempt <= CDC_POLL_MAX_ATTEMPTS; attempt++) {
    const searchRes = searchEvents(event.title);
    if (searchRes.res.status === 200 && searchRes.res.body.includes(event.id)) {
      replicated = true;
      break;
    }
    sleep(CDC_POLL_INTERVAL_S);
  }
  check(replicated, {
    'event replicated to ElasticSearch via CDC within timeout': (ok) => ok === true,
  });

  // 4. Voluntary cancellation + re-hold verification
  const cancelSeatId = generateUuid();
  const customerA = generateUuid();
  const customerB = generateUuid();

  const holdA = holdSeat({
    customerId: customerA,
    eventId: event.id,
    currency: 'BRL',
    items: [
      {
        ticketTierId: tierId,
        seatId: cancelSeatId,
        seatLabel: 'A-01',
        quantity: 1,
        unitPrice: 250.0,
      },
    ],
  });
  check(holdA.res, {
    'initial hold for cancellation check returned 201': (r) => r.status === 201,
  });

  const holdAId = holdA.envelope && holdA.envelope.data ? holdA.envelope.data.id : null;
  if (!holdAId) {
    fail(`Missing reservation id from hold response: ${holdA.res.body}`);
  }

  const cancelled = cancelReservation(holdAId, customerA);
  check(cancelled.res, {
    'DELETE /reserva/{id} returned 200 or 204': (r) => r.status === 200 || r.status === 204,
  });

  const reHoldB = holdSeat({
    customerId: customerB,
    eventId: event.id,
    currency: 'BRL',
    items: [
      {
        ticketTierId: tierId,
        seatId: cancelSeatId,
        seatLabel: 'A-01',
        quantity: 1,
        unitPrice: 250.0,
      },
    ],
  });
  check(reHoldB.res, {
    're-hold after cancellation returned 201': (r) => r.status === 201,
  });

  // 5. Complete Saga: Hold -> Checkout -> Poll convergence
  const sagaSeatId = generateUuid();
  const sagaCustomerId = generateUuid();

  const sagaHold = holdSeat({
    customerId: sagaCustomerId,
    eventId: event.id,
    currency: 'BRL',
    items: [
      {
        ticketTierId: tierId,
        seatId: sagaSeatId,
        seatLabel: 'B-10',
        quantity: 1,
        unitPrice: 250.0,
      },
    ],
  });
  check(sagaHold.res, {
    'saga POST /reserva/hold returned 201': (r) => r.status === 201,
  });

  const reservationId = sagaHold.envelope && sagaHold.envelope.data ? sagaHold.envelope.data.id : null;
  if (!reservationId) {
    fail(`Missing saga reservation id: ${sagaHold.res.body}`);
  }

  const checkout = checkoutReservation({
    reservationId,
    customerId: sagaCustomerId,
    paymentDetails: {
      paymentMethod: 'CREDIT_CARD',
      cardToken: 'tok_visa_test',
      installments: 1,
      customerDocument: '12345678909',
    },
  });
  check(checkout.res, {
    'saga POST /reserva/checkout returned 200 or 202': (r) => r.status === 200 || r.status === 202,
  });

  let finalStatus = '';
  for (let attempt = 1; attempt <= SAGA_POLL_MAX_ATTEMPTS; attempt++) {
    const resCheck = getReservation(reservationId);
    if (resCheck.res.status === 200 && resCheck.envelope && resCheck.envelope.data) {
      finalStatus = resCheck.envelope.data.status;
      if (finalStatus === 'CONFIRMED' || finalStatus === 'PROCESSING_PAYMENT') {
        break;
      }
    }
    sleep(SAGA_POLL_INTERVAL_S);
  }

  check(finalStatus, {
    'reservation reached PROCESSING_PAYMENT or CONFIRMED': (s) =>
      s === 'PROCESSING_PAYMENT' || s === 'CONFIRMED',
  });
}
