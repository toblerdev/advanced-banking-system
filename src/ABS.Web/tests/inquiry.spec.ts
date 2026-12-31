import { expect, test } from '@playwright/test'

const first = { displayName: 'Olivia Parker', customerNumber: 'DEMO0001', customerStatusId: 2 }
const second = { displayName: 'James Mitchell', customerNumber: 'DEMO0002', customerStatusId: 2 }
const base = '/api/preview/customers'
const link = {
  account: { accountType: 'Checking', accountNumber: '9000000001', currentBalance: '999999999999999.99',
    accountStatusCode: 'OP', currencyCode: 'USD' },
  roleCode: 'JOINT_OWNER',
}

test('read-only inquiry, precise balances and clearing the selection', async ({ page }) => {
  await page.route('**/api/**', route => {
    expect(route.request().method()).toBe('GET')
    const url = new URL(route.request().url())
    if (url.pathname === base && url.searchParams.get('q') === 'DEMO0002') return route.fulfill({ json: [second] })
    if (url.pathname === base + '/DEMO0002') return route.fulfill({ json: second })
    if (url.pathname === base + '/DEMO0002/accounts') return route.fulfill({ json: [link] })
    throw Error('Unexpected request')
  })
  await page.goto('/')
  await page.getByRole('button', { name: 'DEMO0002' }).click()
  await page.getByRole('button', { name: /James Mitchell/ }).click()
  for (const value of ['Joint owner', '999999999999999.99', 'USD', 'Open', 'Active']) {
    await expect(page.getByText(value, { exact: true })).toBeVisible()
  }
  await page.getByRole('textbox').fill('Parker')
  await expect(page.getByText('Joint owner', { exact: true })).toHaveCount(0)
  await expect(page.getByText('James Mitchell')).toHaveCount(0)
})

test('invalid input, empty results and rate limits', async ({ page }) => {
  let calls = 0
  await page.route('**/api/**', route => ++calls === 1 ? route.fulfill({ status: 429 }) : route.fulfill({ json: [] }))
  await page.goto('/')
  const input = page.getByRole('textbox')
  await input.fill('0')
  await input.press('Enter')
  await expect(page.getByRole('alert')).toContainText('positive ID')
  expect(calls).toBe(0)
  await input.fill('9223372036854775807')
  await input.press('Enter')
  await expect(page.getByRole('alert')).toContainText('Request limit')
  await page.getByRole('button', { name: 'Retry' }).click()
  await expect(page.getByRole('status')).toContainText('No matches')
})

test('phone layout, keyboard help and late account responses', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 760 })
  let release!: () => void
  const pending = new Promise<void>(resolve => { release = resolve })
  await page.route('**/api/**', async route => {
    const path = new URL(route.request().url()).pathname
    if (path === base) return route.fulfill({ json: [first, second] })
    if (path.endsWith('DEMO0001/accounts')) {
      await pending
      return route.fulfill({ json: [link] })
    }
    if (path.endsWith('/accounts')) return route.fulfill({ json: [] })
    return route.fulfill({ json: path.endsWith('DEMO0001') ? first : second })
  })
  await page.goto('/')
  await page.getByRole('button', { name: 'Guide' }).click()
  await expect(page.getByRole('dialog')).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toBeHidden()
  await page.getByRole('button', { name: 'Morgan' }).click()
  const started = page.waitForRequest('**/DEMO0001/accounts')
  await page.getByRole('button', { name: /Olivia/ }).click()
  await started
  await page.getByRole('button', { name: /James/ }).click()
  await expect(page.getByText(/No accounts are published/)).toBeVisible()
  release()
  await expect(page.getByText('Joint owner', { exact: true })).toHaveCount(0)
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(360)
})
