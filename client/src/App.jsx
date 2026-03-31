import { useState } from 'react'
import { useShape } from '@electric-sql/react'
import './App.css'

const API_URL = 'http://localhost:5000/api/items'
const ELECTRIC_URL = 'http://localhost:3000/v1/shape'

function App() {
  const [newText, setNewText] = useState('')

  const { data: items } = useShape({
    url: ELECTRIC_URL,
    params: { table: 'elastic_test' },
  })

  const addItem = async () => {
    if (!newText.trim()) return
    await fetch(API_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text: newText }),
    })
    setNewText('')
  }

  const deleteItem = async (id) => {
    await fetch(`${API_URL}/${id}`, { method: 'DELETE' })
  }

  return (
    <div style={{ maxWidth: 600, margin: '40px auto', fontFamily: 'sans-serif' }}>
      <h1>Electric SQL Demo</h1>
      <p style={{ color: '#888' }}>
        Data synced in real-time from Postgres via Electric.
        Try inserting rows directly in psql — they appear here instantly.
      </p>

      <div style={{ display: 'flex', gap: 8, marginBottom: 24 }}>
        <input
          value={newText}
          onChange={(e) => setNewText(e.target.value)}
          onKeyDown={(e) => e.key === 'Enter' && addItem()}
          placeholder="Enter some text..."
          style={{ flex: 1, padding: 8, fontSize: 16 }}
        />
        <button onClick={addItem} style={{ padding: '8px 16px', fontSize: 16 }}>
          Add
        </button>
      </div>

      <table style={{ width: '100%', borderCollapse: 'collapse' }}>
        <thead>
          <tr style={{ borderBottom: '2px solid #ddd', textAlign: 'left' }}>
            <th style={{ padding: 8 }}>ID</th>
            <th style={{ padding: 8 }}>Text</th>
            <th style={{ padding: 8 }}>Created</th>
            <th style={{ padding: 8 }}></th>
          </tr>
        </thead>
        <tbody>
          {(items || [])
            .sort((a, b) => Number(a.id) - Number(b.id))
            .map((item) => (
              <tr key={item.id} style={{ borderBottom: '1px solid #eee' }}>
                <td style={{ padding: 8 }}>{item.id}</td>
                <td style={{ padding: 8 }}>{item.text}</td>
                <td style={{ padding: 8 }}>
                  {new Date(item.created_at).toLocaleString()}
                </td>
                <td style={{ padding: 8 }}>
                  <button onClick={() => deleteItem(item.id)} style={{ color: 'red', cursor: 'pointer' }}>
                    ✕
                  </button>
                </td>
              </tr>
            ))}
        </tbody>
      </table>

      {(!items || items.length === 0) && (
        <p style={{ textAlign: 'center', color: '#aaa', marginTop: 24 }}>No items yet</p>
      )}
    </div>
  )
}

export default App
